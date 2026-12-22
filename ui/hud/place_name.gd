class_name PlaceName extends Label
## Names the place the player walks into: a landmark the first time, a biome after a short stay.

## A border crossed back and forth must not flash two names.
const STAY_SECONDS: float = 2.0
const CHECK_SECONDS: float = 0.5
const FADE_SECONDS: float = 0.6
const VISIBLE_SECONDS: float = 2.5

@export var world: World
@export var player: Player

var _shown_biome: String = ""
var _entered_biome: String = ""
var _seconds_in_biome: float = 0.0
var _seconds_since_check: float = 0.0
var _found_landmarks: Dictionary[Vector3i, bool] = {}
var _fade: Tween

func _ready() -> void:
	modulate.a = 0.0

func _process(delta: float) -> void:
	_seconds_since_check += delta
	if world.is_loading or _seconds_since_check < CHECK_SECONDS:
		return
	var elapsed: float = _seconds_since_check
	_seconds_since_check = 0.0
	var block: Vector3i = WorldCoords.world_to_block(player.position)
	var landmark: LandmarkPlan = world.terrain_generator.find_landmark_or_null(block.x, block.z)
	if landmark and not _found_landmarks.has(landmark.origin):
		_found_landmarks[landmark.origin] = true
		_show_name(landmark.landmark.name)
		return
	var biome: String = world.get_biome(block).name
	_seconds_in_biome = _seconds_in_biome + elapsed if biome == _entered_biome else 0.0
	_entered_biome = biome
	var is_name_visible: bool = _fade and _fade.is_running()
	if biome != _shown_biome and not is_name_visible and _seconds_in_biome >= STAY_SECONDS:
		_shown_biome = biome
		_show_name(biome)

func _show_name(place: String) -> void:
	text = place
	if _fade:
		_fade.kill()
	_fade = create_tween()
	_fade.tween_property(self, "modulate:a", 1.0, FADE_SECONDS)
	_fade.tween_interval(VISIBLE_SECONDS)
	_fade.tween_property(self, "modulate:a", 0.0, FADE_SECONDS)
