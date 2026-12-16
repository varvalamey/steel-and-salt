class_name DuelArena
extends Node3D

signal duel_started
signal duel_ended(won: bool)
signal duel_finished(won: bool)
signal interrogation_requested(phase_index: int)
signal transition_started
signal transition_failed

@export var ghost: Ghost
@export var duelist: PlayerDuelist
@export var duel_camera: Camera3D
@export var player_mark: Marker3D
@export var exit_mark: Marker3D
@export var trigger: Area3D
@export var lie_label: Label3D
@export var silver_mesh: MeshInstance3D

@export_group("Rules")
@export_file("*.tscn") var boss_location_path: String
@export var transition_effect: PackedScene
@export var start_on_enter: bool = true
@export var show_ghost_before_duel: bool = true
@export_range(0.0, 5.0, 0.1, "suffix:s") var end_delay: float = 0.8
@export var look_height: float = 1.2

var is_active: bool = false
var player: Player
var _previous_camera: Camera3D
var _finishing: bool = false
var _transitioning: bool = false
var _interrogating: bool = false
var _solved: bool = false
var _boss_room: Node3D
var _circle_poses: Dictionary[Node3D, Transform3D] = {}
var _circle_camera_far: float
var _circle_camera_environment: Environment


func _ready() -> void:
	if ghost == null or duelist == null:
		push_error("%s: не назначены ghost или duelist." % name)
		return

	ghost.target = duelist
	duelist.opponent = ghost
	ghost.visible = show_ghost_before_duel
	ghost.defeated.connect(_on_ghost_defeated)
	ghost.telegraph_changed.connect(_on_telegraph_changed)
	duelist.countered.connect(begin_interrogation)
	if duelist.warmth != null:
		duelist.warmth.depleted.connect(_on_warmth_depleted)
	if player_mark != null:
		ghost.look_at(Vector3(player_mark.global_position.x, ghost.global_position.y, player_mark.global_position.z))
	if trigger != null:
		trigger.body_entered.connect(_on_body_entered)


func start_duel(new_player: Player, play_transition: bool = true) -> void:
	if is_active or _transitioning or _finishing or _solved or new_player == null or ghost == null or duelist == null:
		return

	var controls_were_enabled := new_player.controls_enabled
	player = new_player
	player.controls_enabled = false
	player.velocity = Vector3.ZERO
	_previous_camera = get_viewport().get_camera_3d()
	var effect: Node3D
	if not boss_location_path.is_empty():
		_transitioning = true
		transition_started.emit()
		var request := ResourceLoader.load_threaded_request(boss_location_path, "PackedScene")
		if play_transition and transition_effect != null:
			effect = transition_effect.instantiate() as Node3D
			add_child(effect)
			var source_fov := _previous_camera.fov if is_instance_valid(_previous_camera) else 60.0
			await effect.collapse(_previous_camera)
			if is_instance_valid(_previous_camera):
				_previous_camera.fov = source_fov

		var location: PackedScene
		if request == OK:
			location = await _loaded_boss_location()
		if not _enter_boss_location(location):
			push_error("Could not load a valid boss arena: %s" % boss_location_path)
			if is_instance_valid(effect):
				await effect.reveal()
			if is_instance_valid(player):
				player.controls_enabled = controls_were_enabled
			player = null
			_previous_camera = null
			_transitioning = false
			transition_failed.emit()
			return

	if player_mark != null:
		player.teleport_to(player_mark.global_position)
	player.face_towards(ghost.global_position)
	player.set_duel_stance(true)
	duelist.attacked.connect(player.play_duel_attack)
	duelist.guard_raised.connect(player.play_duel_guard)

	if duel_camera != null:
		var center := player.global_position.lerp(ghost.global_position, 0.55)
		duel_camera.look_at(center + Vector3.UP * look_height)
		duel_camera.reset_physics_interpolation()
		duel_camera.make_current()

	ghost.show()
	if is_instance_valid(effect):
		if _boss_room.has_method("disperse_on_reveal"):
			_boss_room.call("disperse_on_reveal", effect.reveal_duration)
		await effect.reveal()

	_transitioning = false
	is_active = true
	duelist.reset()
	duelist.active = true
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
		duelist.attacked.disconnect(player.play_duel_attack)
		duelist.guard_raised.disconnect(player.play_duel_guard)
		player.set_duel_stance(false)
		if not won and exit_mark != null:
			player.teleport_to(exit_mark.global_position)
		player.controls_enabled = true
		player.set_duel_warning(CombatTypes.Zone.NONE)
	player = null
	if not won and is_instance_valid(_previous_camera):
		_previous_camera.make_current()
	_previous_camera = null
	if not won:
		_leave_boss_location()
		ghost.visible = show_ghost_before_duel
	_finishing = false
	duel_finished.emit(won)


func _loaded_boss_location() -> PackedScene:
	var status := ResourceLoader.load_threaded_get_status(boss_location_path)
	while status == ResourceLoader.THREAD_LOAD_IN_PROGRESS:
		await get_tree().process_frame
		status = ResourceLoader.load_threaded_get_status(boss_location_path)
	return ResourceLoader.load_threaded_get(boss_location_path) as PackedScene if status == ResourceLoader.THREAD_LOAD_LOADED else null


func _enter_boss_location(location: PackedScene) -> bool:
	if location == null or player_mark == null or duel_camera == null:
		return false
	var instance := location.instantiate()
	var player_spawn := instance.get_node_or_null("PlayerSpawn") as Marker3D
	var ghost_spawn := instance.get_node_or_null("BossSpawn") as Marker3D
	var camera_mark := instance.get_node_or_null("CameraMark") as Marker3D
	if not instance is Node3D or player_spawn == null or ghost_spawn == null or camera_mark == null:
		instance.free()
		return false
	_boss_room = instance as Node3D
	add_child(_boss_room)
	# Keep the apartment and its investigation UI loaded during the duel.
	_boss_room.position = Vector3(0, -128, 0)
	for node: Node3D in [player_mark, ghost, duel_camera, lie_label, silver_mesh]:
		if node != null:
			_circle_poses[node] = node.transform
			node.global_position = _boss_room.to_global(node.position)
	player_mark.global_position = player_spawn.global_position
	ghost.global_position = ghost_spawn.global_position
	ghost.look_at(player_mark.global_position)
	ghost.reset_physics_interpolation()
	duel_camera.global_position = camera_mark.global_position
	_circle_camera_far = duel_camera.far
	_circle_camera_environment = duel_camera.environment
	duel_camera.far = 30.0
	duel_camera.environment = _boss_room.get("camera_environment") as Environment
	return true


func _leave_boss_location() -> void:
	if _boss_room == null:
		return
	for node: Node3D in _circle_poses:
		node.transform = _circle_poses[node]
		node.reset_physics_interpolation()
	_circle_poses.clear()
	duel_camera.far = _circle_camera_far
	duel_camera.environment = _circle_camera_environment
	_boss_room.queue_free()
	_boss_room = null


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


func begin_interrogation() -> void:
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
