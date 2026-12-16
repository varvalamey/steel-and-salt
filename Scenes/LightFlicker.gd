extends Timer
## Add as a child of a Light3D. A zero base inherits the light's authored energy.
@export var enabled := true:
	set(value):
		enabled = value
		if is_node_ready():
			_cancel()
			if enabled:
				_schedule()
@export_range(0.0, 16.0, 0.001, "or_greater") var base_energy := 0.0
@export_range(0.0, 16.0, 0.001, "or_greater") var min_energy := 0.07
@export_range(0.0, 16.0, 0.001, "or_greater") var max_energy := 0.1
@export_range(0.0, 1.0, 0.01) var probability := 0.9
@export_range(0.3, 5.0, 0.05, "suffix:s") var duration := 0.9
@export_range(1.0, 60.0, 0.1, "suffix:s") var min_interval := 5.0
@export_range(1.0, 90.0, 0.1, "suffix:s") var max_interval := 12.0
@export_range(1, 5) var oscillations := 2
@export_range(0.0, 1.0, 0.01) var smoothness := 0.7
@export_range(0.0, 1.0, 0.01) var deep_dip_chance := 0.3

var _light: Light3D
var _original: float
var _tween: Tween
var _rng := RandomNumberGenerator.new()

func _ready() -> void:
	_light = get_parent() as Light3D
	if not _light:
		push_warning("LightFlicker needs a Light3D parent.")
		return
	_original = _light.light_energy
	one_shot = true
	_rng.randomize()
	timeout.connect(_on_timeout)
	if enabled:
		_schedule()

func _base() -> float:
	return base_energy if base_energy > 0.0 else _original

func _schedule() -> void:
	if not enabled or not _light:
		return
	_light.light_energy = _base()
	start(_rng.randf_range(min_interval, maxf(min_interval, max_interval)))

func _on_timeout() -> void:
	if not enabled or not _light:
		return
	if _rng.randf() >= probability:
		_schedule()
		return
	var count := _rng.randi_range(1, oscillations)
	# Keep even the shortest series slow enough to avoid rapid flashes.
	var cycle := maxf(duration / count, 0.42)
	var base := _base()
	var low := minf(min_energy, base)
	var high := maxf(max_energy, base)
	_tween = create_tween().set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	for i in count:
		var depth := _rng.randf_range(0.25, 0.56)
		if _rng.randf() < deep_dip_chance:
			depth = _rng.randf_range(0.75, 1.0)
		var dip := lerpf(base, low, depth)
		var rebound := base if i == count - 1 else _rng.randf_range(base, high)
		var fall := cycle * lerpf(0.18, 0.46, smoothness)
		_tween.tween_property(_light, "light_energy", dip, fall)
		_tween.tween_property(_light, "light_energy", rebound, cycle - fall)
	_tween.tween_callback(_schedule)

func _cancel() -> void:
	stop()
	if _tween:
		_tween.kill()
	if is_instance_valid(_light):
		_light.light_energy = _original

func _exit_tree() -> void:
	_cancel()
