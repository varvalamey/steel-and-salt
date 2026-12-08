class_name Ghost
extends Node3D

enum State { INACTIVE, IDLE, WINDUP, RECOVER, STAGGERED, DEFEATED }

signal telegraph_changed(zone: CombatTypes.Zone)
signal phase_changed(index: int, total: int)
signal defeated

@export var target: PlayerDuelist
@export var phases: Array[GhostPhase] = []

@export_group("Visuals")
@export var body_mesh: MeshInstance3D
@export var head_marker: MeshInstance3D
@export var arm_marker: MeshInstance3D
@export var body_marker: MeshInstance3D
@export var legs_marker: MeshInstance3D
@export var rapier: MeshInstance3D
@export var body_color: Color = Color(0.7, 0.85, 1.0, 0.45)
@export var marker_idle_color: Color = Color(0.8, 0.9, 1.0, 0.12)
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
var _blade_tween: Tween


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
			marker.material_override = _make_material(marker_idle_color)
	if body_mesh != null:
		_body_material = _make_material(body_color)
		body_mesh.material_override = _body_material
	_refresh_visuals()


func _process(delta: float) -> void:
	if state in [State.INACTIVE, State.STAGGERED, State.DEFEATED]:
		return

	if state == State.IDLE or state == State.WINDUP:
		_update_guard(delta)
	_state_time_left -= delta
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
	if state in [State.INACTIVE, State.STAGGERED, State.DEFEATED]:
		return CombatTypes.AttackResult.IGNORED
	if zone == guard_zone:
		return CombatTypes.AttackResult.DEFLECTED
	return CombatTypes.AttackResult.HIT


func _enter_idle() -> void:
	_state_time_left = randf_range(phase.idle_time_min, maxf(phase.idle_time_min, phase.idle_time_max))
	_set_state(State.IDLE)
	_update_guard(0.0)


func _clear_exchange() -> void:
	_guard_time_left = 0.0
	_strikes_remaining = 0
	_last_strike = CombatTypes.Zone.NONE
	_set_strike_zone(CombatTypes.Zone.NONE)
	_set_guard(CombatTypes.Zone.NONE)
	_move_blade(Vector3.ZERO, 0.0)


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
	_move_blade(Vector3(_strike_pitch(zone), 0.68, 0.34), _state_time_left)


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
	_move_blade(Vector3(_strike_pitch(zone), -0.8, -0.18), 0.06)
	if _blade_tween != null:
		_blade_tween.tween_property(rapier, "rotation", Vector3.ZERO, maxf(phase.recover_time - 0.06, 0.05))


func _strike_pitch(zone: CombatTypes.Zone) -> float:
	match zone:
		CombatTypes.Zone.HEAD: return 0.42
		CombatTypes.Zone.LEGS: return -0.46
		_: return 0.0


func _move_blade(pose: Vector3, duration: float) -> void:
	if rapier == null:
		return
	if _blade_tween != null:
		_blade_tween.kill()
		_blade_tween = null
	if duration <= 0.0:
		rapier.rotation = pose
	else:
		_blade_tween = create_tween()
		_blade_tween.tween_property(rapier, "rotation", pose, duration)


func _set_strike_zone(zone: CombatTypes.Zone) -> void:
	if strike_zone != zone:
		strike_zone = zone
		telegraph_changed.emit(zone)


func _set_state(new_state: State) -> void:
	state = new_state
	_refresh_visuals()


func _update_guard(delta: float) -> void:
	_guard_time_left -= delta
	if _guard_time_left <= 0.0:
		_guard_time_left = phase.guard_change_interval
		_set_guard(CombatTypes.random_zone(guard_zone))


func _set_guard(zone: CombatTypes.Zone) -> void:
	if zone != guard_zone:
		guard_zone = zone
		_refresh_visuals()


func _refresh_visuals() -> void:
	for zone: CombatTypes.Zone in _markers:
		var marker := _markers[zone]
		if marker != null:
			(marker.material_override as StandardMaterial3D).albedo_color = guard_color if zone == guard_zone else marker_idle_color
	if _body_material != null:
		_body_material.albedo_color = stagger_color if state in [State.STAGGERED, State.DEFEATED] else body_color


static func _make_material(color: Color) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	return material
