@tool
class_name ChunkMesherSnapshotTest extends RefCounted
## Meshes a fixed set of chunks and compares a hash of every surface with the saved baseline,
## then times the mesher. Run: ChunkMesherSnapshotTest.run_all() (execute_script).
## Delete BASELINE_PATH to record a new baseline.

const BASELINE_PATH: String = "user://chunk_mesher_snapshot.json"
const SEED: int = 3293283
const TIMING_PASSES: int = 5

static func run_all() -> void:
	var cases: Dictionary[String, ChunkData] = _build_cases()
	var hashes: Dictionary = {}
	for case_name: String in cases:
		hashes[case_name] = _hash_surfaces(_mesh(cases[case_name], _case_position(case_name)))

	if not FileAccess.file_exists(BASELINE_PATH):
		var file: FileAccess = FileAccess.open(BASELINE_PATH, FileAccess.WRITE)
		file.store_string(JSON.stringify(hashes))
		print("Snapshot: baseline recorded for %d chunks" % hashes.size())
	else:
		var baseline: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(BASELINE_PATH))
		var failures: int = 0
		for case_name: String in hashes:
			if baseline.get(case_name) != hashes[case_name]:
				failures += 1
				printerr("Snapshot mismatch: %s" % case_name)
		if baseline.size() != hashes.size():
			failures += 1
			printerr("Snapshot: %d cases, baseline has %d" % [hashes.size(), baseline.size()])
		print("Snapshot: %s" % ("all %d chunks match" % hashes.size() if failures == 0 else "%d FAILED" % failures))

	_time(cases)

static func _mesh(data: ChunkData, chunk_position: Vector3i) -> Array:
	var surfaces: ChunkSurfaces = ChunkMesher.build(data, chunk_position)
	return [] if surfaces.is_empty() else [surfaces.blocks, surfaces.plants]

static func _build_cases() -> Dictionary[String, ChunkData]:
	var cases: Dictionary[String, ChunkData] = {
		"one_cube": ChunkHelper.fill_one_cube(),
		"checkerboard": ChunkHelper.fill_checkerboard(),
		"full": ChunkHelper.fill_full(),
		"one_block_on_floor": ChunkHelper.fill_one_block_on_floor(),
		"one_block_step": ChunkHelper.fill_one_block_step(),
		"one_block_pit": ChunkHelper.fill_one_block_pit(),
		"inside_corner": ChunkHelper.fill_inside_corner(),
		"two_block_wide_tunnel": ChunkHelper.fill_two_block_wide_tunnel(),
		"border_crossing": ChunkHelper.fill_border_crossing(),
	}
	var generator: TerrainGenerator = TerrainGenerator.new(SEED)
	for z: int in range(-3, 3):
		for x: int in range(-3, 3):
			for y: int in range(-1, 5):
				var data: ChunkData = generator.generate(Vector3i(x, y, z))
				if data.needs_mesh():
					cases["gen_%d_%d_%d" % [x, y, z]] = data
	return cases

static func _case_position(case_name: String) -> Vector3i:
	if not case_name.begins_with("gen_"):
		return Vector3i.ZERO
	var parts: PackedStringArray = case_name.split("_")
	return Vector3i(parts[1].to_int(), parts[2].to_int(), parts[3].to_int())

static func _hash_surfaces(surfaces: Array) -> String:
	var bytes: PackedByteArray = PackedByteArray()
	for arrays: Array in surfaces:
		bytes.append_array(var_to_bytes(arrays.size()))
		if arrays.is_empty():
			continue
		bytes.append_array((arrays[Mesh.ARRAY_VERTEX] as PackedVector3Array).to_byte_array())
		bytes.append_array((arrays[Mesh.ARRAY_NORMAL] as PackedVector3Array).to_byte_array())
		bytes.append_array((arrays[Mesh.ARRAY_TEX_UV] as PackedVector2Array).to_byte_array())
		bytes.append_array((arrays[Mesh.ARRAY_TEX_UV2] as PackedVector2Array).to_byte_array())
	if surfaces.is_empty():
		return "empty"
	var context: HashingContext = HashingContext.new()
	context.start(HashingContext.HASH_SHA256)
	context.update(bytes)
	return context.finish().hex_encode()

static func _time(cases: Dictionary[String, ChunkData]) -> void:
	var generated: Array[String] = []
	for case_name: String in cases:
		if case_name.begins_with("gen_"):
			generated.append(case_name)
	var pass_durations: Array[int] = []
	for pass_index: int in TIMING_PASSES:
		var start: int = Time.get_ticks_usec()
		for case_name: String in generated:
			_mesh(cases[case_name], _case_position(case_name))
		pass_durations.append(Time.get_ticks_usec() - start)
	pass_durations.sort()
	var best_ms: float = pass_durations[0] / 1000.0 / generated.size()
	var median_ms: float = pass_durations[TIMING_PASSES / 2] / 1000.0 / generated.size()
	print("Timing: %d generated chunks, per chunk best %.3f ms, median %.3f ms" % [generated.size(), best_ms, median_ms])
