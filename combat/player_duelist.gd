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
@export_range(0.0, 1.0, 0.01, "suffix:s") var parry_window: float = 0.16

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
			_pending_attack = CombatTypes.AttackResult.IGNORED
			prepare_defense()
			_set_counter_ready(false)

var counter_ready: bool = false
var guard_zone: CombatTypes.Zone = CombatTypes.Zone.NONE
var _timed_parry: bool = false
var player: Player
var _pending_attack := CombatTypes.AttackResult.IGNORED


func _ready() -> void:
	if input == null or concentration == null:
		push_error("%s: не назначены input или concentration." % name)
		return

	input.attack_requested.connect(_on_attack_requested)
	input.block_requested.connect(_on_block_requested)
	input.counter_requested.connect(_on_counter_requested)
	input.aim_changed.connect(_on_aim_changed)


func _on_aim_changed(zone: CombatTypes.Zone) -> void:
	if is_instance_valid(player):
		player.set_duel_aim(zone)


func _process(_delta: float) -> void:
	# Результат известен в начале выпада, контакт с Веспер — на 36% анимации.
	if _pending_attack != CombatTypes.AttackResult.IGNORED and is_instance_valid(player) \
			and player.duel_move_progress() >= 0.36:
		Sfx.PlayImpact(_pending_attack == CombatTypes.AttackResult.DEFLECTED, false)
		_pending_attack = CombatTypes.AttackResult.IGNORED


func reset() -> void:
	prepare_defense()
	_set_counter_ready(false)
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
	Sfx.PlayImpact(result != CombatTypes.DefenseResult.HIT, result == CombatTypes.DefenseResult.PARRIED)
	defended.emit(zone, result)
	return result


func _on_block_requested(zone: CombatTypes.Zone) -> void:
	if not active or opponent == null or player == null:
		return

	var remaining := opponent.time_until_strike()
	if player.try_duel_guard(zone, remaining):
		guard_zone = zone
		_timed_parry = remaining <= parry_window
		guard_raised.emit(zone)


func _on_attack_requested(zone: CombatTypes.Zone) -> void:
	if not active or opponent == null or player == null or not player.try_duel_attack(zone):
		return

	var result := opponent.receive_attack(zone)
	_pending_attack = result
	Sfx.PlaySwing()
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
