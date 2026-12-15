extends Node3D
## Attach to an existing Rime GLB or instance ClueFrost and choose a marker ID.
@export var clue_id: StringName
@export var glow_color := Color(0.65, 0.87, 1.0)
@export_range(0.0, 3.0, 0.01) var emission := 0.72
@export_range(0.1, 4.0, 0.01) var frost_scale := 1.0
@export_range(0.0, 1.0, 0.01) var opacity := 0.93
@export_range(0.0, 2.0, 0.01) var pulse_speed := 0.65
@export_range(0.0, 0.2, 0.01) var pulse_amount := 0.045
@export_range(1.0, 20.0, 0.1) var visibility_distance := 7.0
@export var pattern: Texture2D

var _ice: ShaderMaterial
var _transition: Tween

func _ready() -> void:
	var surface := get_node_or_null("Filaments") as MeshInstance3D
	if surface == null:
		surface = get_node("Hoarfrost fern filaments") as MeshInstance3D
	var original := surface.get_active_material(0) as BaseMaterial3D
	_ice = ShaderMaterial.new()
	_ice.shader = preload("res://Scenes/Frost/clue_frost.gdshader")
	_ice.set_shader_parameter("branches", pattern if pattern else original.albedo_texture)
	_ice.set_shader_parameter("tint", glow_color)
	_ice.set_shader_parameter("emission", emission)
	_ice.set_shader_parameter("opacity", opacity)
	_ice.set_shader_parameter("pulse_speed", pulse_speed)
	_ice.set_shader_parameter("pulse_amount", pulse_amount)
	_ice.set_shader_parameter("fade_distance", visibility_distance)
	surface.material_override = _ice
	surface.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	surface.visibility_range_end = visibility_distance
	scale *= frost_scale
	add_to_group(&"clue_frost")

func set_response(value: float, immediate := false) -> void:
	if _transition:
		_transition.kill()
	if immediate:
		_ice.set_shader_parameter("response", value)
	else:
		_transition = create_tween()
		_transition.tween_property(_ice, "shader_parameter/response", value, 0.26)
