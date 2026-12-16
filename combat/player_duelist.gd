class_name PlayerDuelist
extends Node

signal attacked(zone: CombatTypes.Zone, result: CombatTypes.AttackResult)
signal guard_raised(zone: CombatTypes.Zone)
signal defended(zone: CombatTypes.Zone, result: CombatTypes.DefenseResult)
signal counter_ready_changed(ready: bool)
signal countered
signal counter_failed

@export var input: DuelInput
@export var concentration: Concentration
@export var warmth: Warmth
@export var opponent: Ghost

@export_group("Timing")
@export_range(0.05, 1.0, 0.01, "suffix:s") var defense_window: float = 0.38
@export_range(0.0, 1.0, 0.01, "suffix:s") var parry_window: float = 0.16
@export_range(0.0, 2.0, 0.01, "suffix:s") var attack_cooldown: float = 0.35

@export_group("Concentration")
@export var block_gain: float = 24.0
@export var parry_gain: float = 32.0
@export var attack_hit_gain: float = 18.0

var active: bool = false:
	set(value):
		active = value
		if input != null:
			input.active = value
		if not value:
			prepare_defense()
			_set_counter_ready(false)

var counter_ready: bool = false
var guard_zone: CombatTypes.Zone = CombatTypes.Zone.NONE
var _timed_parry: bool = false
var _attack_cooldown_left: float = 0.0


func _ready() -> void:
	if input == null or concentration == null:
		push_error("%s: не назначены input или concentration." % name)
		return

	input.attack_requested.connect(_on_attack_requested)
	input.block_requested.connect(_on_block_requested)
	input.counter_requested.connect(_on_counter_requested)


func _process(delta: float) -> void:
	_attack_cooldown_left = maxf(_attack_cooldown_left - delta, 0.0)


func reset() -> void:
	prepare_defense()
	_set_counter_ready(false)
	_attack_cooldown_left = 0.0
	concentration.reset()
	if warmth != null:
		warmth.reset()


func prepare_defense() -> void:
	guard_zone = CombatTypes.Zone.NONE
	_timed_parry = false


func receive_strike(zone: CombatTypes.Zone) -> CombatTypes.DefenseResult:
	var result := CombatTypes.DefenseResult.HIT
	if active and guard_zone == zone:
		result = CombatTypes.DefenseResult.PARRIED if _timed_parry else CombatTypes.DefenseResult.BLOCKED
		var was_full := concentration.is_full
		concentration.add(parry_gain if _timed_parry else block_gain)
		if was_full:
			_set_counter_ready(true)
	elif active and warmth != null:
		warmth.take_hit()

	prepare_defense()
	defended.emit(zone, result)
	return result


func _on_block_requested(zone: CombatTypes.Zone) -> void:
	if not active or opponent == null:
		return

	var remaining := opponent.time_until_strike()
	if remaining > 0.0 and remaining <= defense_window:
		guard_zone = zone
		_timed_parry = remaining <= parry_window
		guard_raised.emit(zone)


func _on_attack_requested(zone: CombatTypes.Zone) -> void:
	if not active or opponent == null or _attack_cooldown_left > 0.0:
		return

	_attack_cooldown_left = attack_cooldown
	var result := opponent.receive_attack(zone)
	if result == CombatTypes.AttackResult.HIT:
		concentration.add(attack_hit_gain)
	attacked.emit(zone, result)


func _on_counter_requested() -> void:
	if not active or opponent == null:
		return

	if not counter_ready or not concentration.spend():
		counter_failed.emit()
		return

	_set_counter_ready(false)
	countered.emit()


func _set_counter_ready(value: bool) -> void:
	if counter_ready != value:
		counter_ready = value
		counter_ready_changed.emit(value)
