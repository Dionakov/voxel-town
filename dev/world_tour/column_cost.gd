extends SceneTree
## Generates and meshes patches of whole chunk columns in several worlds, as streaming does.

const SEEDS: Array[int] = [1, 42, 3293283]
const PATCHES_PER_SEED: int = 5
const PATCH_SIDE: int = 4
const SPREAD_CHUNKS: int = 150


func _initialize() -> void:
	var generate_usec: int = 0
	var mesh_usec: int = 0
	var triangle_count: int = 0
	var slowest_usec: int = 0
	for world_seed: int in SEEDS:
		var generator: TerrainGenerator = TerrainGenerator.new(world_seed)
		var rng: RandomNumberGenerator = RandomNumberGenerator.new()
		rng.seed = 7
		var columns: Array[Vector2i] = []
		for patch_index: int in PATCHES_PER_SEED:
			var corner: Vector2i = Vector2i(rng.randi_range(-SPREAD_CHUNKS, SPREAD_CHUNKS), rng.randi_range(-SPREAD_CHUNKS, SPREAD_CHUNKS))
			for index: int in PATCH_SIDE * PATCH_SIDE:
				@warning_ignore("integer_division")
				columns.append(corner + Vector2i(index % PATCH_SIDE, index / PATCH_SIDE))
		for column: Vector2i in columns:
			for layer: int in World.WORLD_HEIGHT:
				var chunk_position: Vector3i = Vector3i(column.x, layer, column.y)
				var start_usec: int = Time.get_ticks_usec()
				var data: ChunkData = generator.generate(chunk_position)
				var generated_usec: int = Time.get_ticks_usec()
				if data.needs_mesh():
					var surfaces: ChunkSurfaces = ChunkMesher.build(data, chunk_position)
					if not surfaces.blocks.is_empty():
						@warning_ignore("integer_division")
						triangle_count += surfaces.blocks[Mesh.ARRAY_VERTEX].size() / 3
				var done_usec: int = Time.get_ticks_usec()
				generate_usec += generated_usec - start_usec
				mesh_usec += done_usec - generated_usec
				slowest_usec = maxi(slowest_usec, done_usec - start_usec)
	var column_count: int = SEEDS.size() * PATCHES_PER_SEED * PATCH_SIDE * PATCH_SIDE
	print("COST per column of %d chunks: generate %.2f ms, mesh %.2f ms, %d triangles; slowest chunk %.1f ms" % [
		World.WORLD_HEIGHT, generate_usec / 1000.0 / column_count, mesh_usec / 1000.0 / column_count, triangle_count / column_count, slowest_usec / 1000.0])
	quit()
