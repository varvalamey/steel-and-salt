extends Node3D
## Runs the existing CSG Blockout pawn when this scene is played directly.

const PlayerConfig = preload("res://addons/csg_blockout/scripts/csg_blockout_config.gd")
const Pawn = preload("res://addons/csg_blockout/scripts/runtime/csg_test_pawn.gd")

@onready var player_spawn: Marker3D = $PlayerSpawn


func _ready() -> void:
	# The add-on launcher creates its own pawn when using Play From Here.
	if get_tree().current_scene != self:
		return

	var player := Pawn.new()
	player.name = "WalkthroughPlayer"
	player.setup(PlayerConfig.get_config().get_player_metrics(), player_spawn.global_transform)
	add_child(player)
