extends Node3D

@export_range(0.2, 4.0, 0.05, "suffix:s") var collapse_duration := 1.8
@export_range(0.2, 3.0, 0.05, "suffix:s") var reveal_duration := 0.8
@export_range(0.0, 1.0, 0.01) var vignette := 0.75
@export_range(0.0, 0.08, 0.001) var distortion := 0.045
@export_range(0.0, 8.0, 0.1, "suffix:rad/s") var spin := 2.4
@export_range(1, 200) var salt_count := 80
@export_range(0.0, 1.0, 0.01) var vortex_smoke_opacity := 0.48

@onready var _screen: ShaderMaterial = $Screen/Overlay.material
@onready var _salt: GPUParticles3D = $Salt
@onready var _smoke: GPUParticles3D = $Smoke


func _input(_event: InputEvent) -> void:
	get_viewport().set_input_as_handled()


func collapse(camera: Camera3D) -> void:
	_screen.set_shader_parameter("vignette", vignette)
	_screen.set_shader_parameter("distortion", distortion)
	_salt.amount = salt_count
	var smoke_mesh := _smoke.draw_pass_1 as QuadMesh
	var smoke_material := smoke_mesh.material as ShaderMaterial
	smoke_material.set_shader_parameter("tint", Color(0.055, 0.065, 0.09, vortex_smoke_opacity))
	for particles: GPUParticles3D in [_salt, _smoke]:
		(particles.process_material as ShaderMaterial).set_shader_parameter("spin", spin)
		particles.emitting = true

	var tween := create_tween().set_parallel()
	tween.tween_method(_set_pull, 0.0, 1.0, collapse_duration).set_trans(Tween.TRANS_SINE)
	tween.tween_method(_set_blackout, 0.0, 1.0, collapse_duration * 0.58) \
		.set_delay(collapse_duration * 0.42).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
	if is_instance_valid(camera):
		tween.tween_property(camera, "fov", camera.fov * 0.88, collapse_duration).set_trans(Tween.TRANS_SINE)
	await tween.finished
	_salt.hide()
	_smoke.hide()


func reveal() -> void:
	_set_pull(0.0)
	var tween := create_tween()
	tween.tween_method(_set_blackout, 1.0, 0.0, reveal_duration).set_trans(Tween.TRANS_SINE)
	await tween.finished
	$Screen.hide()
	set_process_input(false)
	queue_free()


func _set_pull(value: float) -> void:
	_screen.set_shader_parameter("pull", value)
	for particles: GPUParticles3D in [_salt, _smoke]:
		(particles.process_material as ShaderMaterial).set_shader_parameter("pull", value)


func _set_blackout(value: float) -> void:
	_screen.set_shader_parameter("blackout", value)
