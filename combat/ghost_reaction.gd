extends SkeletonModifier3D
## Реакция поверх стойки или выпада, без перезапуска основной анимации Веспер.

var _clip: Animation
var _attacker: Player
var _blocked: bool
var _bones := PackedInt32Array()


func play(clip: Animation, attacker: Player, blocked: bool) -> void:
	_clip = clip
	_attacker = attacker
	_blocked = blocked
	var skeleton := get_skeleton()
	_bones.resize(clip.get_track_count())
	for track in clip.get_track_count():
		_bones[track] = skeleton.find_bone(clip.track_get_path(track).get_subname(0))
	active = true


func stop() -> void:
	active = false
	_attacker = null
	_clip = null


func _process_modification_with_delta(_delta: float) -> void:
	if not is_instance_valid(_attacker):
		stop()
		return
	# Подставить клинок до контакта, отшатнуться только после него.
	var progress := _attacker.duel_move_progress()
	if progress >= 1.0:
		stop()
		return
	var weight := smoothstep(0.10, 0.34, progress) if _blocked else smoothstep(0.36, 0.47, progress)
	weight *= 1.0 - smoothstep(0.62, 0.94, progress)
	if weight <= 0.0:
		return

	var skeleton := get_skeleton()
	var time := progress * _clip.length
	for track in _bones.size():
		var bone := _bones[track]
		match _clip.track_get_type(track):
			Animation.TYPE_ROTATION_3D:
				var rotation := skeleton.get_bone_pose_rotation(bone)
				skeleton.set_bone_pose_rotation(bone, rotation.slerp(_clip.rotation_track_interpolate(track, time), weight))
			Animation.TYPE_POSITION_3D:
				var position := skeleton.get_bone_pose_position(bone)
				skeleton.set_bone_pose_position(bone, position.lerp(_clip.position_track_interpolate(track, time), weight))
