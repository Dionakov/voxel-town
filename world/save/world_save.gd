class_name WorldSave extends RefCounted
## Knows the save files and their formats; nothing else does. One folder per world:
## - world.json: seed, block palette, and one section per saved system. JSON: readable when
##   something's wrong.
## - edits.bin: the edit store (ChunkMap), with FileAccess.store_var(). Never objects.
## The world is the generator plus the edits: chunks are never saved.

const WORLDS_DIR: String = "user://worlds"
const WORLD_FILE: String = "world.json"
const EDITS_FILE: String = "edits.bin"
const SEED_KEY: String = "seed"
const BLOCKS_KEY: String = "blocks"

class State:
	var terrain_seed: int
	## Chunk position -> {edit index -> block id}, see ChunkMap.
	var edits: Dictionary[Vector3i, Dictionary] = {}
	## Section name -> what that system's export_data() returned: plain data only.
	var sections: Dictionary[String, Dictionary] = {}

var _folder: String

func _init(world_name: String) -> void:
	_folder = WORLDS_DIR.path_join(world_name)

func get_folder() -> String:
	return _folder

func exists() -> bool:
	var world_path: String = _folder.path_join(WORLD_FILE)
	return FileAccess.file_exists(world_path) or FileAccess.file_exists(world_path + ".bak")

## Returns false (and the previous save is untouched) on failure.
func write(state: State) -> bool:
	var start_usec: int = Time.get_ticks_usec()
	var error: Error = DirAccess.make_dir_recursive_absolute(_folder)
	if error != OK:
		push_error("Can't create %s: %s" % [_folder, error_string(error)])
		return false

	var world: Dictionary = {}
	for section_name: String in state.sections:
		assert(section_name != SEED_KEY and section_name != BLOCKS_KEY, "Reserved save key: %s" % section_name)
		world[section_name] = state.sections[section_name]
	world[SEED_KEY] = state.terrain_seed
	# Block names in id order: ids are assigned at startup and may change, names don't.
	world[BLOCKS_KEY] = _get_block_names()
	var world_path: String = _folder.path_join(WORLD_FILE)
	var edits_path: String = _folder.path_join(EDITS_FILE)
	if not _write_safely(world_path, func(file: FileAccess) -> void: file.store_string(JSON.stringify(world, "\t"))):
		return false
	if not _write_safely(edits_path, func(file: FileAccess) -> void: file.store_var(state.edits)):
		return false

	print("Saved world in %.2f ms: %s %d B, %s %d B (%d edited chunks)" % [
		(Time.get_ticks_usec() - start_usec) / 1000.0,
		WORLD_FILE, _get_file_size(world_path), EDITS_FILE, _get_file_size(edits_path), state.edits.size()])
	return true

## Returns null if the save can't be read (error already reported).
func read() -> State:
	var world: Variant = _read_with_backup(_folder.path_join(WORLD_FILE), func(path: String) -> Variant:
		return JSON.parse_string(FileAccess.get_file_as_string(path)))
	if not world is Dictionary:
		push_error("Can't read %s in %s" % [WORLD_FILE, _folder])
		return null
	var edits: Variant = _read_with_backup(_folder.path_join(EDITS_FILE), func(path: String) -> Variant:
		var file: FileAccess = FileAccess.open(path, FileAccess.READ)
		return file.get_var() if file else null)
	if not edits is Dictionary:
		push_error("Can't read %s in %s" % [EDITS_FILE, _folder])
		return null

	_move_to_sections(world)
	var state: State = State.new()
	# JSON numbers are all floats: each section's import_data() converts its own.
	state.terrain_seed = int(world.get(SEED_KEY, 0))
	state.edits = _remap_edits(edits, world.get(BLOCKS_KEY, []))
	for key: String in world:
		if key != SEED_KEY and key != BLOCKS_KEY and world[key] is Dictionary:
			state.sections[key] = world[key]
	return state

## Saves from before sections kept the time at the top level and the camera angles in "player".
static func _move_to_sections(world: Dictionary) -> void:
	if world.has("time"):
		return
	world["time"] = {"day": world.get("day", 1), "time_of_day": world.get("time_of_day", 0.0)}
	var player: Variant = world.get("player", {})
	if player is Dictionary:
		world["camera"] = {"horizontal_angle": player.get("horizontal_angle", 0.0), "vertical_angle": player.get("vertical_angle", 0.0)}

## Saved id -> current id, by name. A block that no longer exists becomes air.
static func _remap_edits(saved_edits: Dictionary, saved_block_names: Array) -> Dictionary[Vector3i, Dictionary]:
	var current_id_by_name: Dictionary[String, int] = {}
	for type: BlockType in BlockRegistry.block_types:
		current_id_by_name[type.name] = type.id
	var current_ids: PackedInt32Array = PackedInt32Array()
	for saved_name: String in saved_block_names:
		if not current_id_by_name.has(saved_name):
			push_warning("Saved block '%s' doesn't exist anymore: loaded as air" % saved_name)
		current_ids.append(current_id_by_name.get(saved_name, BlockRegistry.AIR_ID))

	var edits: Dictionary[Vector3i, Dictionary] = {}
	for chunk_position: Vector3i in saved_edits:
		var saved_chunk_edits: Dictionary = saved_edits[chunk_position]
		var chunk_edits: Dictionary = {}
		for index: int in saved_chunk_edits:
			var saved_id: int = saved_chunk_edits[index]
			chunk_edits[index] = current_ids[saved_id] if saved_id < current_ids.size() else BlockRegistry.AIR_ID
		edits[chunk_position] = chunk_edits
	return edits

static func _get_block_names() -> Array[String]:
	var names: Array[String] = []
	for type: BlockType in BlockRegistry.block_types:
		names.append(type.name)
	return names

## Writes path.tmp, then renames: path -> path.bak, path.tmp -> path. A crash while writing
## leaves the previous save intact.
static func _write_safely(path: String, writer: Callable) -> bool:
	var tmp_path: String = path + ".tmp"
	var file: FileAccess = FileAccess.open(tmp_path, FileAccess.WRITE)
	if file == null:
		push_error("Can't write %s: %s" % [tmp_path, error_string(FileAccess.get_open_error())])
		return false
	writer.call(file)
	var write_error: Error = file.get_error()
	file.close()
	if write_error != OK:
		push_error("Can't write %s: %s" % [tmp_path, error_string(write_error)])
		return false

	var backup_path: String = path + ".bak"
	if FileAccess.file_exists(path):
		if FileAccess.file_exists(backup_path):
			DirAccess.remove_absolute(backup_path)
		DirAccess.rename_absolute(path, backup_path)
	var error: Error = DirAccess.rename_absolute(tmp_path, path)
	if error != OK:
		push_error("Can't rename %s to %s: %s" % [tmp_path, path, error_string(error)])
		return false
	return true

## Reads path with reader (path -> value, null on failure); falls back to path.bak.
static func _read_with_backup(path: String, reader: Callable) -> Variant:
	for candidate: String in [path, path + ".bak"]:
		if not FileAccess.file_exists(candidate):
			continue
		var value: Variant = reader.call(candidate)
		if value != null:
			if candidate != path:
				push_warning("%s unreadable or missing: loaded %s" % [path, candidate])
			return value
	return null

static func _get_file_size(path: String) -> int:
	var file: FileAccess = FileAccess.open(path, FileAccess.READ)
	return file.get_length() if file else -1
