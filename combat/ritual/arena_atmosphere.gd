extends Node3D

@export var camera_environment: Environment
@export_range(0.0, 2.0, 0.05) var smoke_density := 1.25
@export_range(0.0, 1.0, 0.01) var smoke_opacity := 0.55
@export_range(0.0, 1.0, 0.01) var smoke_speed := 0.15
@export_range(0, 80) var dust_count := 22

var _mist_materials: Array[ShaderMaterial] = []


func _ready() -> void:
	for card: MeshInstance3D in $Mist.get_children():
		var material := card.material_override as ShaderMaterial
		if not _mist_materials.has(material):
			_mist_materials.append(material)
			material.set_shader_parameter("opacity", smoke_opacity)
			material.set_shader_parameter("speed", smoke_speed)
	_set_density(smoke_density)
	$Dust.amount = maxi(dust_count, 1)
	$Dust.emitting = dust_count > 0


func disperse_on_reveal(duration: float) -> void:
	var start := smoke_density * 1.4
	_set_density(start)
	create_tween().tween_method(_set_density, start, smoke_density, duration).set_trans(Tween.TRANS_SINE)


func _set_density(value: float) -> void:
	for material in _mist_materials:
		material.set_shader_parameter("density", value)
