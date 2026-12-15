extends Node3D

@export var camera_environment: Environment
@export_range(0, 80) var dust_count := 22


func _ready() -> void:
	# Composite fog behind the translucent ghost and combat cues.
	var priority := -3
	for layer: MeshInstance3D in [$SkyWhite/Mist_1, $SkyWhite/Mist_2, $SkyWhite/Mist_3]:
		var material := layer.material_override.duplicate() as ShaderMaterial
		layer.material_override = material
		material.render_priority = priority
		priority += 1
	$Dust.amount = maxi(dust_count, 1)
	$Dust.emitting = dust_count > 0


func disperse_on_reveal(duration: float) -> void:
	# Animate private copies so the next duel starts with the authored densities.
	var reveal := create_tween().set_parallel().set_trans(Tween.TRANS_SINE)
	for layer: MeshInstance3D in [$SkyWhite/Mist_1, $SkyWhite/Mist_2, $SkyWhite/Mist_3]:
		var material := layer.material_override as ShaderMaterial
		var density: float = material.get_shader_parameter("density")
		material.set_shader_parameter("density", minf(density * 1.4, 1.0))
		reveal.tween_property(material, "shader_parameter/density", density, duration)
