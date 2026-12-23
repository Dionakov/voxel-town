extends GdUnitTestSuite

const SPECIES_DIR: String = "res://world/generation/features/trees"
## The middle of a chunk's floor: the largest tree fits around it.
const BASE: Vector3i = Vector3i(8, 0, 8)

## A chunk only looks for trees that far, so a larger one would be cut at the chunk's border.
func test_no_tree_is_larger_than_the_limits() -> void:
	for file: String in ResourceLoader.list_directory(SPECIES_DIR):
		var species: TreeSpecies = load(SPECIES_DIR.path_join(file))
		for trunk_height: int in range(species.min_trunk_height, species.max_trunk_height + 1):
			var cells: Array[Vector3i] = _draw_and_get_cells(species, trunk_height)
			assert_array(cells).append_failure_message(file).is_not_empty()
			for cell: Vector3i in cells:
				var from_base: Vector3i = (cell - BASE).abs()
				assert_int(maxi(from_base.x, from_base.z)).append_failure_message("%s, trunk of %d" % [file, trunk_height]).is_less_equal(TreePlacer.MAX_SPREAD)
				assert_int(cell.y - BASE.y).append_failure_message("%s, trunk of %d" % [file, trunk_height]).is_less(TreePlacer.MAX_HEIGHT)

func _draw_and_get_cells(species: TreeSpecies, trunk_height: int) -> Array[Vector3i]:
	var canvas: ChunkCanvas = ChunkCanvas.new(ChunkData.filled_with(BlockRegistry.AIR_ID).blocks.duplicate(), ChunkData.CHUNK_BLOCK_COUNT)
	var placer: TreePlacer = TreePlacer.new(0, null)
	placer.draw(canvas, Vector3i.ZERO, [TreePlacer.TreePlan.new(BASE, species, trunk_height)])
	var cells: Array[Vector3i] = []
	for x: int in ChunkData.coords_with_padding:
		for y: int in ChunkData.coords_with_padding:
			for z: int in ChunkData.coords_with_padding:
				if canvas.get_block(Vector3i(x, y, z)) != BlockRegistry.AIR_ID:
					cells.append(Vector3i(x, y, z))
	return cells
