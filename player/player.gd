class_name Player
extends CharacterBody3D
## Нора в режиме расследования: ходьба относительно камеры, быстрый шаг, подъём на ступеньки,
## камера из-за правого плеча с проверкой стен.
## На время дуэли управление отключается через controls_enabled.

const DUEL_READY := &"performance/Ready"
const DUEL_AIM: Dictionary[CombatTypes.Zone, StringName] = {
	CombatTypes.Zone.HEAD: &"stances/AimHead",
	CombatTypes.Zone.ARM: &"stances/AimArm",
	CombatTypes.Zone.BODY: &"stances/AimBody",
	CombatTypes.Zone.LEGS: &"stances/AimLegs",
}
const CAMERA_CLEARANCE: float = 0.32
const CAMERA_RETRACT_RESPONSE: float = 14.0
const CAMERA_RETURN_RESPONSE: float = 5.5
const CAMERA_ORBIT_RESPONSE: float = 18.0
const CAMERA_MAX_RETRACT_SPEED: float = 7.5

@export_group("Movement")
@export var walk_speed: float = 3.0
## Скорость при удержании fast_walk (Shift).
@export var fast_walk_speed: float = 6.0
@export var acceleration: float = 10.0
## Как быстро модель разворачивается в сторону движения.
@export var turn_speed: float = 10.0
## Максимальная высота ступеньки, на которую игрок заходит без прыжка.
@export var step_height: float = 0.35

@export_group("Camera")
@export var mouse_sensitivity: float = 0.003

@export_group("Character Model")
## Модель с корнем Node3D, лицом к -Z. Включает скелет и AnimationPlayer.
@export var character_scene: PackedScene
@export var performance: AnimationLibrary
@export var stances: AnimationLibrary
## Путь внутри character_scene. Пусто — используется первый AnimationPlayer в модели.
@export var animation_player_path: NodePath
@export var idle_animation: StringName = &"idle"
## При отсутствии idle-клипа можно использовать статичный кадр другой анимации.
@export var idle_pose_time: float = -1.0
@export var walk_animation: StringName = &"walk"
@export var fast_walk_animation: StringName = &"fast_walk"
@export var fast_walk_playback_rate: float = 1.0
@export_range(0.1, 4.0, 0.05) var duel_move_speed: float = 2.0

## false — игрок не ходит и не крутит камеру (дуэль, катсцены). Гравитация продолжает работать.
var controls_enabled: bool = true

@onready var _model: Node3D = $Model
@onready var _camera_pivot: Node3D = $CameraPivot
@onready var _pitch_pivot: Node3D = $CameraPivot/PitchPivot
@onready var _camera_cast: ShapeCast3D = $CameraPivot/PitchPivot/CameraCast
@onready var _camera_mount: Node3D = $CameraPivot/PitchPivot/CameraMount
@onready var _camera: Camera3D = $CameraPivot/PitchPivot/CameraMount/Camera3D
@onready var _camera_axis: Vector3 = _camera_mount.position.normalized()
@onready var _camera_rest_distance: float = _camera_mount.position.length()
@onready var _camera_distance: float = _camera_rest_distance

var _gravity: float = ProjectSettings.get_setting("physics/3d/default_gravity")
var _animation_player: AnimationPlayer
var _in_duel := false
var _duel_stance := DUEL_READY
var _camera_orbit: Basis
var _last_step_half := -1
var _step_cooldown := 0.0


func _ready() -> void:
	_mount_character()
	_camera_cast.add_exception(self)
	_camera_orbit = _pitch_pivot.global_basis
	_camera_mount.top_level = true
	_camera_mount.global_basis = Basis.IDENTITY
	_place_camera()
	_camera.global_basis = _pitch_pivot.global_basis
	reset_physics_interpolation()
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	elif event is InputEventMouseButton and event.pressed \
			and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	elif controls_enabled and event is InputEventMouseMotion \
			and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		_camera_pivot.rotate_y(-event.relative.x * mouse_sensitivity)
		_pitch_pivot.rotation.x = clampf(_pitch_pivot.rotation.x - event.relative.y * mouse_sensitivity,
				deg_to_rad(-65.0), deg_to_rad(35.0))
		_camera.global_basis = _pitch_pivot.global_basis


func _physics_process(delta: float) -> void:
	if not is_on_floor():
		velocity.y -= _gravity * delta

	var input := Vector2.ZERO
	if controls_enabled:
		input = Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var direction := _camera_pivot.global_basis * Vector3(input.x, 0.0, input.y)
	direction.y = 0.0
	direction = direction.normalized() * input.length()

	var fast_walk := Input.is_action_pressed("fast_walk")
	var speed := fast_walk_speed if fast_walk else walk_speed
	var horizontal := Vector3(velocity.x, 0.0, velocity.z)
	horizontal = horizontal.lerp(direction * speed, clampf(acceleration * delta, 0.0, 1.0))
	velocity.x = horizontal.x
	velocity.z = horizontal.z

	if direction.length_squared() > 0.001:
		var target_yaw := atan2(-direction.x, -direction.z)
		_model.rotation.y = lerp_angle(_model.rotation.y, target_yaw, turn_speed * delta)

	var actual_motion := horizontal
	if not _try_step_up(horizontal * delta):
		move_and_slide()
		actual_motion = get_real_velocity()
	var motion := Vector2(actual_motion.x, actual_motion.z)
	_update_model_animation(motion, fast_walk)
	_update_footsteps(delta, motion, fast_walk)
	_update_camera(delta)


func _update_footsteps(delta: float, motion: Vector2, fast_walk: bool) -> void:
	_step_cooldown = maxf(0.0, _step_cooldown - delta)
	if _in_duel or not controls_enabled or not is_on_floor() or motion.length_squared() <= 0.04 \
			or _animation_player == null or not _animation_player.is_playing() \
			or _animation_player.current_animation not in [walk_animation, fast_walk_animation]:
		_last_step_half = -1
		return

	# В Walk_4F и Walk_Sword стопы касаются пола в начале и середине цикла.
	var half := int(_animation_player.current_animation_position >= _animation_player.current_animation_length * 0.5)
	if half != _last_step_half:
		_last_step_half = half
		# Смена темпа перезапускает анимацию с первой стопы.
		if _step_cooldown <= 0.0:
			Sfx.PlayStep(fast_walk)
			_step_cooldown = 0.22


func _update_camera(delta: float) -> void:
	var desired_basis := _pitch_pivot.global_basis
	var orbit_basis := _camera_orbit.slerp(desired_basis, 1.0 - exp(-CAMERA_ORBIT_RESPONSE * delta))
	var desired_direction := desired_basis * _camera_axis
	var orbit_direction := orbit_basis * _camera_axis
	var desired_clearance := _camera_clearance(desired_direction)
	var orbit_clearance := desired_clearance if orbit_direction.is_equal_approx(desired_direction) else _camera_clearance(orbit_direction)
	var target_distance := maxf(0.0, minf(desired_clearance, orbit_clearance) - CAMERA_CLEARANCE)
	var response := CAMERA_RETRACT_RESPONSE if target_distance < _camera_distance else CAMERA_RETURN_RESPONSE
	var next_distance := maxf(lerpf(_camera_distance, target_distance, 1.0 - exp(-response * delta)),
			_camera_distance - CAMERA_MAX_RETRACT_SPEED * delta)

	# У угла сначала сокращаем дистанцию, потом доводим камеру по дуге.
	if orbit_clearance < next_distance:
		orbit_basis = _camera_orbit
		orbit_clearance = _camera_clearance(orbit_basis * _camera_axis)

	_camera_distance = minf(next_distance, orbit_clearance)
	_camera_orbit = orbit_basis
	_place_camera()


func _camera_clearance(direction: Vector3) -> float:
	var cast_distance := _camera_rest_distance + CAMERA_CLEARANCE
	_camera_cast.target_position = _pitch_pivot.global_basis.inverse() * direction * cast_distance
	_camera_cast.force_shapecast_update()
	return cast_distance * _camera_cast.get_closest_collision_safe_fraction() if _camera_cast.is_colliding() else cast_distance


func _place_camera() -> void:
	_camera_mount.global_position = _pitch_pivot.global_position + (_camera_orbit * _camera_axis) * _camera_distance


## Смена позиции между камерами дуэли и исследования происходит без интерполяции.
func teleport_to(point: Vector3) -> void:
	global_position = point
	velocity = Vector3.ZERO
	_update_camera(0.0)
	reset_physics_interpolation()


func _mount_character() -> void:
	if character_scene == null:
		return

	var instance := character_scene.instantiate()
	if not instance is Node3D:
		push_warning("Player character_scene must have a Node3D root.")
		instance.free()
		return

	$Model/Skin.add_child(instance)
	$Model/Placeholder.hide()
	if not animation_player_path.is_empty():
		_animation_player = instance.get_node_or_null(animation_player_path) as AnimationPlayer
	else:
		var players := instance.find_children("*", "AnimationPlayer", true, false)
		if not players.is_empty():
			_animation_player = players[0] as AnimationPlayer
	if _animation_player != null and performance != null:
		_animation_player.add_animation_library(&"performance", performance)
	if _animation_player != null and stances != null:
		_animation_player.add_animation_library(&"stances", stances)
		_animation_player.playback_default_blend_time = 0.14
	_update_model_animation(Vector2.ZERO, false)


func _update_model_animation(motion: Vector2, fast_walk: bool) -> void:
	if _animation_player == null or _in_duel:
		return

	var next_animation := idle_animation
	var playback_rate := 1.0
	if controls_enabled and is_on_floor() and motion.length_squared() > 0.04:
		next_animation = walk_animation
		if fast_walk:
			if _animation_player.has_animation(fast_walk_animation):
				next_animation = fast_walk_animation
				playback_rate = fast_walk_playback_rate
			elif walk_speed > 0.0:
				playback_rate = fast_walk_speed / walk_speed

	if not _animation_player.has_animation(next_animation):
		return

	_animation_player.speed_scale = playback_rate
	var hold_pose := next_animation == idle_animation and idle_pose_time >= 0.0
	if hold_pose:
		if _animation_player.assigned_animation != next_animation or _animation_player.is_playing():
			_animation_player.play(next_animation, 0.0)
			_animation_player.seek(idle_pose_time, true)
			_animation_player.pause()
	elif _animation_player.assigned_animation != next_animation:
		_animation_player.play(next_animation, 0.15)


## Мгновенно развернуть модель лицом к точке (например, к призраку в начале дуэли).
func face_towards(point: Vector3) -> void:
	var offset := point - global_position
	if Vector2(offset.x, offset.z).length_squared() < 0.0001:
		return
	_model.global_rotation.y = atan2(-offset.x, -offset.z)
	_model.reset_physics_interpolation()


func set_duel_stance(enabled: bool) -> void:
	_in_duel = enabled
	_duel_stance = DUEL_READY
	if _animation_player == null or performance == null:
		return
	_animation_player.clear_queue()
	_animation_player.speed_scale = 1.0
	if enabled:
		_animation_player.play(DUEL_READY, 0.15)
	else:
		_update_model_animation(Vector2.ZERO, false)


func set_duel_aim(zone: CombatTypes.Zone) -> void:
	if not _in_duel or _animation_player == null or stances == null:
		return
	var next: StringName = DUEL_AIM.get(zone, DUEL_READY)
	if next == _duel_stance or not _animation_player.has_animation(next):
		return

	# Во время удара или блока меняем только стойку, в которую вернёмся.
	if _animation_player.current_animation == _duel_stance:
		_animation_player.play(next)
	else:
		_animation_player.clear_queue()
		_animation_player.queue(next)
	_duel_stance = next


func try_duel_attack(zone: CombatTypes.Zone) -> bool:
	match zone:
		CombatTypes.Zone.HEAD:
			return _try_duel_move(&"performance/High_Lunge")
		CombatTypes.Zone.LEGS:
			return _try_duel_move(&"performance/Low_Sweep")
		_:
			return _try_duel_move(&"performance/Run_Lunge")


func try_duel_guard(zone: CombatTypes.Zone, time_to_strike: float) -> bool:
	if time_to_strike <= 0.0:
		return false
	match zone:
		CombatTypes.Zone.HEAD:
			return _try_duel_move(&"performance/Guard_High", time_to_strike)
		CombatTypes.Zone.ARM:
			return _try_duel_move(&"performance/Guard_Right", time_to_strike)
		_:
			return _try_duel_move(&"performance/Guard_Body", time_to_strike)


func _try_duel_move(clip: StringName, time_to_strike: float = 0.0) -> bool:
	# Очередь AnimationPlayer возвращает Нору в стойку после завершения приёма.
	if not _in_duel or _animation_player == null or _animation_player.current_animation != _duel_stance:
		return false
	if not _animation_player.has_animation(clip):
		return false
	var speed := duel_move_speed * _animation_player.speed_scale
	if speed <= 0.0 or time_to_strike > _animation_player.get_animation(clip).length / speed:
		return false
	_animation_player.play(clip, 0.06, duel_move_speed)
	_animation_player.queue(_duel_stance)
	return true


func duel_move_progress() -> float:
	if not _in_duel or _animation_player == null or not _animation_player.is_playing() \
			or _animation_player.current_animation == _duel_stance:
		return 1.0
	return _animation_player.current_animation_position / _animation_player.current_animation_length


func set_duel_warning(zone: CombatTypes.Zone) -> void:
	$Model/DuelTelegraph.mark_zone(zone)


## Шаг вверх: если впереди препятствие не выше step_height и за ним пол, поднимаем игрока на него.
## true — шаг сделан, move_and_slide в этом кадре не нужен.
func _try_step_up(motion: Vector3) -> bool:
	if not is_on_floor() or motion.length_squared() < 1e-8:
		return false
	var from := global_transform
	if not test_move(from, motion):
		return false
	var up := Vector3.UP * step_height
	if test_move(from, up):
		return false
	var raised := from.translated(up)
	if test_move(raised, motion):
		return false
	var ahead := raised.translated(motion)
	var hit := KinematicCollision3D.new()
	if not test_move(ahead, -up, hit):
		return false
	var probe := hit.get_position() + motion.normalized() * 0.02 # чуть дальше края, чтобы попасть в верх ступеньки
	var query := PhysicsRayQueryParameters3D.create(
		probe + Vector3.UP * 0.05, probe - Vector3.UP * 0.05, collision_mask, [get_rid()])
	var ground := get_world_3d().direct_space_state.intersect_ray(query)
	if ground.is_empty() or ground.normal.angle_to(Vector3.UP) > floor_max_angle:
		return false
	global_position = ahead.origin + hit.get_travel()
	velocity.y = 0.0
	return true
