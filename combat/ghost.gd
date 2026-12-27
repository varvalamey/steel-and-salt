class_name Ghost
extends Node3D

enum State { INACTIVE, IDLE, WINDUP, RECOVER, STAGGERED, DEFEATED }

const Reaction = preload("res://combat/ghost_reaction.gd")
const ZONE_SUFFIX: Dictionary[CombatTypes.Zone, String] = {
	CombatTypes.Zone.HEAD: "Head",
	CombatTypes.Zone.ARM: "Arm",
	CombatTypes.Zone.BODY: "Body",
	CombatTypes.Zone.LEGS: "Legs",
}

signal telegraph_changed(zone: CombatTypes.Zone)
signal phase_changed(index: int, total: int)
signal defeated

@export var target: PlayerDuelist
@export var phases: Array[GhostPhase] = []

@export_group("Visuals")
@export var combat_animations: AnimationLibrary
@export var head_marker: MeshInstance3D
@export var arm_marker: MeshInstance3D
@export var body_marker: MeshInstance3D
@export var legs_marker: MeshInstance3D
@export var body_color: Color = Color(0.72, 0.88, 1.0, 0.82)
@export var guard_color: Color = Color(0.35, 0.6, 1.0, 0.9)
@export var stagger_color: Color = Color(1.0, 0.95, 0.6, 0.7)

var state: State = State.INACTIVE
var guard_zone: CombatTypes.Zone = CombatTypes.Zone.NONE
var strike_zone: CombatTypes.Zone = CombatTypes.Zone.NONE
var phase_index: int = 0
var phase: GhostPhase:
	get:
		return phases[phase_index]

var _state_time_left: float = 0.0
var _guard_time_left: float = 0.0
var _strikes_remaining: int = 0
var _last_strike: CombatTypes.Zone = CombatTypes.Zone.NONE
var _markers: Dictionary[CombatTypes.Zone, MeshInstance3D] = {}
var _body_material: StandardMaterial3D
var _reaction := Reaction.new()
@onready var _animation: AnimationPlayer = $Visual/AnimationPlayer
@onready var _skeleton: Skeleton3D = $Visual/Vesper/Skeleton3D


func _ready() -> void:
	if phases.is_empty():
		phases.append(GhostPhase.new())
	_markers = {
		CombatTypes.Zone.HEAD: head_marker,
		CombatTypes.Zone.ARM: arm_marker,
		CombatTypes.Zone.BODY: body_marker,
		CombatTypes.Zone.LEGS: legs_marker,
	}
	for marker: MeshInstance3D in _markers.values():
		if marker != null:
			marker.material_override = _make_material(guard_color)
	_animation.add_animation_library(&"combat", combat_animations)
	_skeleton.add_child(_reaction)
	_animation.play(&"Idle")
	_setup_materials()
	_refresh_visuals()


func _setup_materials() -> void:
	# У костюма и волос общий материал. Сохраняем отдельную текстуру лица.
	var costume: MeshInstance3D = _skeleton.get_node("Costume")
	var hair: MeshInstance3D = _skeleton.get_node("FaceHair")
	_body_material = costume.get_active_material(0).duplicate()
	_body_material.vertex_color_use_as_albedo = true
	_body_material.rim_enabled = true
	_body_material.rim = 0.45
	for mesh: MeshInstance3D in [costume, hair]:
		mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		mesh.set_surface_override_material(0, _body_material)

	var face: StandardMaterial3D = hair.get_active_material(1).duplicate()
	face.cull_mode = BaseMaterial3D.CULL_BACK
	face.albedo_color = Color(0.74, 0.9, 1.0, 1.0)
	face.emission_enabled = true
	face.emission_texture = face.albedo_texture
	face.emission = Color(0.52, 0.66, 0.85)
	hair.set_surface_override_material(1, face)


func _process(delta: float) -> void:
	if state in [State.INACTIVE, State.STAGGERED, State.DEFEATED]:
		return

	if state == State.IDLE or state == State.WINDUP:
		_update_guard(delta)
	_state_time_left -= delta
	# В момент собственного укола Веспер должна завершить выпад.
	if state == State.WINDUP:
		_reaction.influence = smoothstep(0.0, 0.13, _state_time_left)
	elif state == State.RECOVER:
		_reaction.influence = smoothstep(0.0, 0.10, phase.recover_time - _state_time_left)
	else:
		_reaction.influence = 1.0
	if _state_time_left > 0.0:
		return

	match state:
		State.IDLE:
			_strikes_remaining = phase.strikes_per_series
			_next_strike()
		State.WINDUP:
			_strike()
		State.RECOVER:
			if _strikes_remaining > 0:
				_next_strike()
			else:
				_enter_idle()


func begin_duel() -> void:
	_clear_exchange()
	phase_changed.emit(phase_index, phases.size())
	_enter_idle()


func stop_duel() -> void:
	_clear_exchange()
	_set_state(State.INACTIVE)


func suspend_for_interrogation() -> void:
	_clear_exchange()
	_set_state(State.STAGGERED)


func advance_phase() -> void:
	if phase_index + 1 >= phases.size():
		_set_state(State.DEFEATED)
		defeated.emit()
		return

	phase_index += 1
	begin_duel()


func time_until_strike() -> float:
	return _state_time_left if state == State.WINDUP else 0.0


func receive_attack(zone: CombatTypes.Zone) -> CombatTypes.AttackResult:
	if state in [State.INACTIVE, State.STAGGERED, State.DEFEATED] or not ZONE_SUFFIX.has(zone):
		return CombatTypes.AttackResult.IGNORED
	var blocked := zone == guard_zone
	var clip := ("Deflect" if blocked else "Hit") + ZONE_SUFFIX[zone]
	if target != null and target.player != null:
		_reaction.play(combat_animations.get_animation(clip), target.player, blocked)
	return CombatTypes.AttackResult.DEFLECTED if blocked else CombatTypes.AttackResult.HIT


func _enter_idle() -> void:
	_state_time_left = randf_range(phase.idle_time_min, maxf(phase.idle_time_min, phase.idle_time_max))
	_update_guard(0.0)
	_set_state(State.IDLE)


func _clear_exchange() -> void:
	_reaction.stop()
	_guard_time_left = 0.0
	_strikes_remaining = 0
	_last_strike = CombatTypes.Zone.NONE
	_set_strike_zone(CombatTypes.Zone.NONE)
	_set_guard(CombatTypes.Zone.NONE)


func _next_strike() -> void:
	_begin_windup(_choose_zone(_last_strike))


func _choose_zone(exclude: CombatTypes.Zone) -> CombatTypes.Zone:
	var available: Array[CombatTypes.Zone] = []
	for zone: CombatTypes.Zone in phase.attack_zones:
		if zone != CombatTypes.Zone.NONE and zone != exclude:
			available.append(zone)
	if not available.is_empty():
		return available.pick_random()
	if exclude != CombatTypes.Zone.NONE:
		return exclude
	return CombatTypes.Zone.BODY


func _begin_windup(zone: CombatTypes.Zone) -> void:
	if target != null:
		target.prepare_defense()
	_state_time_left = phase.windup_time
	_set_state(State.WINDUP)
	_set_strike_zone(zone)
	var clip := "combat/Strike" + ZONE_SUFFIX[zone]
	var duration := phase.windup_time + phase.recover_time
	_animation.play(clip, 0.08, _animation.get_animation(clip).length / duration)
	_animation.seek(0.0)


func _strike() -> void:
	var zone := strike_zone
	if target != null:
		target.receive_strike(zone)

	# Последний пропущенный удар может синхронно завершить дуэль.
	if state != State.WINDUP:
		return
	_last_strike = zone
	_strikes_remaining -= 1
	_set_strike_zone(CombatTypes.Zone.NONE)
	_state_time_left = phase.recover_time
	_set_state(State.RECOVER)


func _set_strike_zone(zone: CombatTypes.Zone) -> void:
	if strike_zone != zone:
		strike_zone = zone
		telegraph_changed.emit(zone)


func _set_state(new_state: State) -> void:
	state = new_state
	match state:
		State.IDLE:
			_play_guard()
		State.INACTIVE:
			_animation.play(&"Idle", 0.15)
		State.STAGGERED:
			_animation.play(&"combat/Stagger", 0.09)
		State.DEFEATED:
			_animation.play(&"combat/Defeat", 0.1)
	_refresh_visuals()


func _update_guard(delta: float) -> void:
	_guard_time_left -= delta
	if _guard_time_left <= 0.0:
		_guard_time_left = phase.guard_change_interval
		_set_guard(CombatTypes.random_zone(guard_zone))


func _set_guard(zone: CombatTypes.Zone) -> void:
	if zone != guard_zone:
		guard_zone = zone
		if state == State.IDLE and zone != CombatTypes.Zone.NONE:
			_play_guard()
		_refresh_visuals()


func _play_guard() -> void:
	_animation.play("combat/Guard" + ZONE_SUFFIX[guard_zone], 0.18)


func _refresh_visuals() -> void:
	for zone: CombatTypes.Zone in _markers:
		var marker := _markers[zone]
		if marker != null:
			marker.visible = zone == guard_zone
	if _body_material != null:
		_body_material.albedo_color = stagger_color if state in [State.STAGGERED, State.DEFEATED] else body_color


static func _make_material(color: Color) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	material.no_depth_test = true
	material.render_priority = 1
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	return material
