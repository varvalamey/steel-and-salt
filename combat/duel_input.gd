class_name DuelInput
extends Node

signal attack_requested(zone: CombatTypes.Zone)
signal block_requested(zone: CombatTypes.Zone)
signal counter_requested
signal aim_changed(zone: CombatTypes.Zone)

const ZONE_ACTIONS: Dictionary[CombatTypes.Zone, StringName] = {
	CombatTypes.Zone.HEAD: &"duel_zone_head",
	CombatTypes.Zone.ARM: &"duel_zone_arm",
	CombatTypes.Zone.BODY: &"duel_zone_body",
	CombatTypes.Zone.LEGS: &"duel_zone_legs",
}

var active: bool = false:
	set(value):
		active = value
		_held_zones.clear()
		_set_aim(CombatTypes.Zone.NONE)

var current_zone: CombatTypes.Zone = CombatTypes.Zone.NONE
var _aim_zone: CombatTypes.Zone = CombatTypes.Zone.NONE
var _held_zones: Array[CombatTypes.Zone] = []


func _process(_delta: float) -> void:
	if active:
		_update_zone()


func _unhandled_input(event: InputEvent) -> void:
	if not active:
		return

	_update_zone()
	if event.is_action_pressed(&"duel_attack"):
		attack_requested.emit(current_zone)
	elif event.is_action_pressed(&"duel_block"):
		block_requested.emit(current_zone)
	elif event.is_action_pressed(&"duel_counter"):
		counter_requested.emit()
	else:
		return

	get_viewport().set_input_as_handled()


func _update_zone() -> void:
	for zone: CombatTypes.Zone in ZONE_ACTIONS:
		if Input.is_action_pressed(ZONE_ACTIONS[zone]):
			if not _held_zones.has(zone):
				_held_zones.append(zone)
		else:
			_held_zones.erase(zone)

	_set_aim(CombatTypes.Zone.NONE if _held_zones.is_empty() else _held_zones.back())


func _set_aim(zone: CombatTypes.Zone) -> void:
	# Без удержания кнопки удар по-прежнему идёт в корпус, но меч остаётся в стойке.
	current_zone = CombatTypes.Zone.BODY if active and zone == CombatTypes.Zone.NONE else zone
	if _aim_zone != zone:
		_aim_zone = zone
		aim_changed.emit(zone)
