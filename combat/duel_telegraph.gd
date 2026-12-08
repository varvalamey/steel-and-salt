extends MeshInstance3D

const CENTERS: Dictionary[int, Vector3] = {
	CombatTypes.Zone.HEAD: Vector3(0.0, 1.62, -0.08),
	CombatTypes.Zone.ARM: Vector3(0.20, 1.12, 0.0),
	CombatTypes.Zone.BODY: Vector3(0.0, 1.11, -0.03),
	CombatTypes.Zone.LEGS: Vector3(0.0, 0.43, 0.0),
}
const RADII: Dictionary[int, Vector2] = {
	CombatTypes.Zone.HEAD: Vector2(0.18, 0.21),
	CombatTypes.Zone.ARM: Vector2(0.16, 0.33),
	CombatTypes.Zone.BODY: Vector2(0.29, 0.29),
	CombatTypes.Zone.LEGS: Vector2(0.27, 0.38),
}

var _outline := ImmediateMesh.new()


func _ready() -> void:
	mesh = _outline
	var material := StandardMaterial3D.new()
	material.albedo_color = Color("#8fffd7")
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	material.cull_mode = BaseMaterial3D.CULL_DISABLED
	material.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	material.no_depth_test = true
	material_override = material
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	hide()


func mark_zone(zone: int) -> void:
	if not CENTERS.has(zone):
		hide()
		return

	position = CENTERS[zone]
	var radius: Vector2 = RADII[zone]
	_outline.clear_surfaces()
	_outline.surface_begin(Mesh.PRIMITIVE_TRIANGLE_STRIP)
	for step in range(33):
		var point := Vector2.from_angle(TAU * step / 32.0)
		var outer := point * radius
		var inner := point * (radius - Vector2(0.014, 0.014))
		_outline.surface_add_vertex(Vector3(outer.x, outer.y, 0.0))
		_outline.surface_add_vertex(Vector3(inner.x, inner.y, 0.0))
	_outline.surface_end()
	show()
