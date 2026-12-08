class_name Concentration
extends Node

signal changed(value: float, maximum: float)

@export_range(1.0, 100.0, 1.0) var max_value: float = 100.0
var value: float = 0.0
var is_full: bool:
	get:
		return value >= max_value


func add(amount: float) -> void:
	_set_value(value + maxf(amount, 0.0))


func spend() -> bool:
	if not is_full:
		return false

	reset()
	return true


func reset() -> void:
	_set_value(0.0)


func _set_value(new_value: float) -> void:
	new_value = clampf(new_value, 0.0, max_value)
	if not is_equal_approx(new_value, value):
		value = new_value
		changed.emit(value, max_value)
