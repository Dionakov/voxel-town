extends SceneTree
## Loads the game once per seed and saves pictures from chosen spots. Started by world_tour.sh photos.
## Arguments: plan .json, output folder. Plan: {"load_radius": 10, "time_of_day": 0.4, "hud": false, "shots": [
##   {"name", "seed", "at": [x, z], "above_ground": 12, "yaw": degrees, "pitch": degrees}]}
## "y" instead of "above_ground" gives an exact height, e.g. inside a cave.

const FRAMES_BEFORE_PHOTO: int = 6
const LOADING_TIMEOUT_USEC: int = 240_000_000

var _plan: Dictionary
var _output_dir: String


func _initialize() -> void:
	var arguments: PackedStringArray = OS.get_cmdline_user_args()
	_plan = JSON.parse_string(FileAccess.get_file_as_string(arguments[0]))
	_output_dir = arguments[1]
	_take_photos()


func _take_photos() -> void:
	var game: Main = null
	for shot: Dictionary in _plan.shots:
		if game == null or game.new_world_seed != int(shot.seed):
			if game:
				game.queue_free()
				await process_frame
			game = await _start_game(int(shot.seed))
		await _take_photo(game, shot)
	# Not quit(): Godot often aborts on quit while chunk jobs are pending.
	OS.kill(OS.get_process_id())


func _start_game(world_seed: int) -> Main:
	var game: Main = (load("res://main.tscn") as PackedScene).instantiate()
	game.new_world_seed = world_seed
	game.start_fresh = true
	game.world_name = "world_tour"
	game.get_node("World").load_radius = int(_plan.get("load_radius", 10))
	game.get_node("TimeOfDay").time_of_day = float(_plan.get("time_of_day", 0.4))
	game.get_node("TimeOfDay").is_frozen = true
	root.add_child(game)
	await process_frame
	game.player.is_fly_mode = true
	game.get_node("HUD").visible = _plan.get("hud", false)
	game.right_hand.hide()
	return game


func _take_photo(game: Main, shot: Dictionary) -> void:
	var column: Vector2i = Vector2i(int(shot.at[0]), int(shot.at[1]))
	var eye_y: float = shot.get("y", game.world.get_spawn_position(column).y + float(shot.get("above_ground", 2)))
	var player_eyes_y: float = (game.get_node("Player/PlayerEyes") as Node3D).position.y
	game.player.respawn(Vector3(column.x + 0.5, eye_y - player_eyes_y, column.y + 0.5))
	game.player.set_physics_process(false)
	var camera: FirstPersonCamera = game.get_node("FirstPersonCamera")
	camera.horizontal_angle = deg_to_rad(float(shot.get("yaw", 0)))
	camera.vertical_angle = deg_to_rad(float(shot.get("pitch", -10)))
	await process_frame
	game.world.set_focus_chunk(WorldCoords.world_to_chunk(game.player.position))

	# Chunks load much faster when nothing is drawn meanwhile.
	root.disable_3d = true
	var start_usec: int = Time.get_ticks_usec()
	while Time.get_ticks_usec() - start_usec < LOADING_TIMEOUT_USEC:
		await process_frame
		var stats: Dictionary = game.world.get_queue_stats()
		if stats.pending + stats.running + stats.waiting_to_apply == 0 and not game.world.is_loading:
			break
	root.disable_3d = false
	for frame: int in FRAMES_BEFORE_PHOTO:
		await RenderingServer.frame_post_draw
	var path: String = _output_dir.path_join("%s.png" % shot.name)
	root.get_texture().get_image().save_png(path)
	print("PHOTO %s, eye at y %.0f, %s" % [path, eye_y, game.world.get_biome(Vector3i(column.x, 0, column.y)).name])
