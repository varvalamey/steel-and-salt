class_name GhostPhase
extends Resource

@export var title: String = ""
@export_range(1, 4) var strikes_per_series: int = 2
@export var attack_zones: Array[CombatTypes.Zone] = [CombatTypes.Zone.BODY]
@export_range(0.1, 5.0, 0.05, "suffix:s") var windup_time: float = 0.9
@export_range(0.05, 2.0, 0.05, "suffix:s") var recover_time: float = 0.25
@export_range(0.2, 5.0, 0.05, "suffix:s") var idle_time_min: float = 1.2
@export_range(0.2, 5.0, 0.05, "suffix:s") var idle_time_max: float = 2.0
@export_range(0.2, 5.0, 0.05, "suffix:s") var guard_change_interval: float = 1.8
