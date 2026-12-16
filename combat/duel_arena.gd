class_name DuelArena
extends Node3D

signal duel_started
signal duel_ended(won: bool)
signal duel_finished(won: bool)
signal interrogation_requested(phase_index: int)

@export var ghost: Ghost
@export var duelist: PlayerDuelist
@export var duel_camera: Camera3D
@export var player_mark: Marker3D
@export var exit_mark: Marker3D
@export var trigger: Area3D
@export var lie_label: Label3D
@export var silver_mesh: MeshInstance3D

@export_group("Rules")
@export var start_on_enter: bool = true
@export var show_ghost_before_duel: bool = true
@export_range(0.0, 5.0, 0.1, "suffix:s") var end_delay: float = 0.8
@export var look_height: float = 1.2

var is_active: bool = false
var player: Player
var _previous_camera: Camera3D
var _finishing: bool = false
var _interrogating: bool = false
var _solved: bool = false


func _ready() -> void:
	if ghost == null or duelist == null:
		push_error("%s: не назначены ghost или duelist." % name)
		return

	ghost.target = duelist
	duelist.opponent = ghost
	ghost.visible = show_ghost_before_duel
	ghost.defeated.connect(_on_ghost_defeated)
	ghost.telegraph_changed.connect(_on_telegraph_changed)
	duelist.countered.connect(_on_countered)
	if duelist.warmth != null:
		duelist.warmth.depleted.connect(_on_warmth_depleted)
	if player_mark != null:
		ghost.look_at(Vector3(player_mark.global_position.x, ghost.global_position.y, player_mark.global_position.z))
	if trigger != null:
		trigger.body_entered.connect(_on_body_entered)


func start_duel(new_player: Player) -> void:
	if is_active or _finishing or _solved or new_player == null or ghost == null or duelist == null:
		return

	is_active = true
	player = new_player
	player.controls_enabled = false
	if player_mark != null:
		player.teleport_to(player_mark.global_position)
	else:
		player.velocity = Vector3.ZERO
	player.face_towards(ghost.global_position)

	if duel_camera != null:
		_previous_camera = get_viewport().get_camera_3d()
		var center := player.global_position.lerp(ghost.global_position, 0.55)
		duel_camera.look_at(center + Vector3.UP * look_height)
		duel_camera.reset_physics_interpolation()
		duel_camera.make_current()

	duelist.reset()
	duelist.active = true
	ghost.show()
	ghost.begin_duel()
	duel_started.emit()


func set_lie(text: String) -> void:
	if lie_label != null:
		lie_label.text = text
		lie_label.visible = is_active and not text.is_empty()


func submit_fact(correct: bool) -> void:
	if not is_active or not _interrogating:
		return

	_interrogating = false
	if correct:
		ghost.advance_phase()
	else:
		duelist.concentration.reset()
		if duelist.warmth != null:
			duelist.warmth.take_hit()
		if is_active:
			ghost.begin_duel()

	if is_active:
		duelist.active = true


func seal_source() -> void:
	if _solved and silver_mesh != null:
		silver_mesh.show()
		ghost.hide()


func end_duel(won: bool) -> void:
	if not is_active:
		return

	is_active = false
	_finishing = true
	_interrogating = false
	_solved = won
	duelist.active = false
	set_lie("")
	if not won:
		ghost.stop_duel()
	duel_ended.emit(won)

	await get_tree().create_timer(end_delay, false).timeout
	if is_instance_valid(player):
		if not won and exit_mark != null:
			player.teleport_to(exit_mark.global_position)
		player.controls_enabled = true
		player.set_duel_warning(CombatTypes.Zone.NONE)
	player = null
	if not won and is_instance_valid(_previous_camera):
		_previous_camera.make_current()
	_previous_camera = null
	if not won:
		ghost.visible = show_ghost_before_duel
	_finishing = false
	duel_finished.emit(won)


func _on_body_entered(body: Node3D) -> void:
	if start_on_enter and body is Player:
		start_duel.call_deferred(body as Player)


func _on_ghost_defeated() -> void:
	end_duel(true)


func _on_warmth_depleted() -> void:
	end_duel(false)


func _on_telegraph_changed(zone: CombatTypes.Zone) -> void:
	if is_instance_valid(player):
		player.set_duel_warning(zone)


func _on_countered() -> void:
	if not is_active or _interrogating:
		return
	_interrogating = true
	duelist.active = false
	ghost.suspend_for_interrogation()
	if get_signal_connection_list(&"interrogation_requested").is_empty():
		# Боевой полигон без таблицы дела.
		submit_fact(true)
	else:
		interrogation_requested.emit(ghost.phase_index)
