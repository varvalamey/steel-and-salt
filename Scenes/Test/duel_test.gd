extends Node3D

@export var start_in_arena := false

@onready var _arena: DuelArena = $DuelArena
@onready var _player: Player = $Player
@onready var _hint: Label = $Instructions/Hint


func _enter_tree() -> void:
	if not OS.has_feature("editor"):
		hide()
		process_mode = Node.PROCESS_MODE_DISABLED
		queue_free()


func _ready() -> void:
	if not OS.has_feature("editor"):
		return
	_arena.duel_started.connect(_on_duel_started)
	_arena.duel_finished.connect(_on_duel_finished)
	if start_in_arena:
		_arena.start_on_enter = false
		_arena.start_duel.call_deferred(_player, false)


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo and event.physical_keycode == KEY_R:
		get_viewport().set_input_as_handled()
		var result := get_tree().reload_current_scene()
		if result != OK:
			push_error("Could not restart the arena test: %s" % error_string(result))


func _on_duel_started() -> void:
	_hint.text = "R: restart"


func _on_duel_finished(won: bool) -> void:
	if not start_in_arena and not won:
		_hint.text = "WASD: enter the circle again   |   R: restart"

