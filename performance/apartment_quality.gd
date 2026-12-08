extends Node
## Scene-local graphics settings for the apartment walkthrough.

enum Quality { LOW, MEDIUM, HIGH }

@export_enum("Low", "Medium", "High") var preset: int = Quality.MEDIUM

var previous_viewport_settings: Dictionary = {}

@onready var apartment: Node3D = get_parent()
@onready var world_environment: WorldEnvironment = apartment.get_node("Lighting/WorldEnvironment")


func _ready() -> void:
	var viewport := get_viewport()
	for property in [
		&"scaling_3d_scale",
		&"positional_shadow_atlas_size",
		&"positional_shadow_atlas_quad_0",
		&"positional_shadow_atlas_quad_1",
		&"positional_shadow_atlas_quad_2",
		&"positional_shadow_atlas_quad_3",
		&"mesh_lod_threshold",
	]:
		previous_viewport_settings[property] = viewport.get(property)
	world_environment.environment = world_environment.environment.duplicate()
	for argument in OS.get_cmdline_user_args():
		match argument:
			"--apartment-quality=low":
				preset = Quality.LOW
			"--apartment-quality=medium":
				preset = Quality.MEDIUM
			"--apartment-quality=high":
				preset = Quality.HIGH
	apply_preset(preset)


func apply_preset(quality: int) -> void:
	preset = clampi(quality, Quality.LOW, Quality.HIGH)
	var viewport := get_viewport()
	viewport.scaling_3d_scale = 0.75 if preset == Quality.LOW else 1.0
	viewport.positional_shadow_atlas_size = [1024, 2048, 4096][preset]
	viewport.positional_shadow_atlas_quad_0 = Viewport.SHADOW_ATLAS_QUADRANT_SUBDIV_1
	viewport.positional_shadow_atlas_quad_1 = Viewport.SHADOW_ATLAS_QUADRANT_SUBDIV_4
	viewport.positional_shadow_atlas_quad_2 = Viewport.SHADOW_ATLAS_QUADRANT_SUBDIV_4
	viewport.positional_shadow_atlas_quad_3 = Viewport.SHADOW_ATLAS_QUADRANT_SUBDIV_DISABLED
	viewport.mesh_lod_threshold = [1.5, 1.0, 0.75][preset]

	var environment := world_environment.environment
	var forward_plus := RenderingServer.get_current_rendering_method() == "forward_plus"
	environment.ssao_enabled = forward_plus and preset >= Quality.MEDIUM
	environment.ssil_enabled = forward_plus and preset == Quality.HIGH

	for node in apartment.find_children("*", "Light3D", true, false):
		var light := node as Light3D
		light.shadow_enabled = int(light.get_meta("minimum_shadow_quality", 3)) <= preset


func _exit_tree() -> void:
	var viewport := get_viewport()
	if is_instance_valid(viewport):
		for property in previous_viewport_settings:
			viewport.set(property, previous_viewport_settings[property])
