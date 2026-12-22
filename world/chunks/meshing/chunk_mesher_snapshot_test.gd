extends GdUnitTestSuite
## Meshes a fixed set of chunks and compares a hash of every surface with the committed
## baseline. After an intended change to the meshes: make snapshots.

const BASELINE_PATH: String = "res://world/chunks/meshing/chunk_mesher_snapshot.json"
const SEED: int = 3293283
const SnapshotBaseline = preload("res://dev/tests/snapshot_baseline.gd")


func test_meshes_match_the_baseline() -> void:
	var cases: Dictionary[String, ChunkData] = build_cases()
	var hashes: Dictionary = {}
	for case_name: String in cases:
		hashes[case_name] = _hash_surfaces(mesh(cases[case_name], case_position(case_name)))
	assert_array(SnapshotBaseline.mismatches(BASELINE_PATH, hashes)) \
		.append_failure_message("meshes changed; if that's intended, run: make snapshots") \
		.is_empty()


static func mesh(data: ChunkData, chunk_position: Vector3i) -> Array:
	var surfaces: ChunkSurfaces = ChunkMesher.build(data, chunk_position)
	return [] if surfaces.is_empty() else [surfaces.blocks, surfaces.plants, surfaces.water]


static func build_cases() -> Dictionary[String, ChunkData]:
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


static func case_position(case_name: String) -> Vector3i:
	if not case_name.begins_with("gen_"):
		return Vector3i.ZERO
	var parts: PackedStringArray = case_name.split("_")
	return Vector3i(parts[1].to_int(), parts[2].to_int(), parts[3].to_int())


static func _hash_surfaces(surfaces: Array) -> String:
	if surfaces.is_empty():
		return "empty"
	var bytes: PackedByteArray = PackedByteArray()
	for arrays: Array in surfaces:
		bytes.append_array(var_to_bytes(arrays.size()))
		if arrays.is_empty():
			continue
		bytes.append_array((arrays[Mesh.ARRAY_VERTEX] as PackedVector3Array).to_byte_array())
		bytes.append_array((arrays[Mesh.ARRAY_NORMAL] as PackedVector3Array).to_byte_array())
		bytes.append_array((arrays[Mesh.ARRAY_TEX_UV] as PackedVector2Array).to_byte_array())
		bytes.append_array((arrays[Mesh.ARRAY_TEX_UV2] as PackedVector2Array).to_byte_array())
	var context: HashingContext = HashingContext.new()
	context.start(HashingContext.HASH_SHA256)
	context.update(bytes)
	return context.finish().hex_encode()
