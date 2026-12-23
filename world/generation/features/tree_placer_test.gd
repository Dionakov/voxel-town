extends GdUnitTestSuite

const SPECIES_DIR: String = "res://world/generation/features/trees"
## The middle of a chunk's floor: the largest tree fits around it.
const BASE: Vector3i = Vector3i(8, 0, 8)
const TRUNK_HEIGHT: int = 8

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

func test_cones_and_columns_end_in_a_single_leaf_above_the_trunk() -> void:
	for canopy: TreeSpecies.Canopy in [TreeSpecies.Canopy.CONE, TreeSpecies.Canopy.COLUMN]:
		var highest: Array[Vector3i] = _draw_and_get_cells(_species(canopy), TRUNK_HEIGHT).filter(func(cell: Vector3i) -> bool: return cell.y > BASE.y + TRUNK_HEIGHT)
		assert_array(highest).contains_exactly([BASE + Vector3i.UP * (TRUNK_HEIGHT + 1)])

func test_a_flat_canopy_leaves_the_trunk_bare_under_its_top() -> void:
	var cells: Array[Vector3i] = _draw_and_get_cells(_species(TreeSpecies.Canopy.FLAT), TRUNK_HEIGHT)
	assert_bool(cells.has(BASE + Vector3i(2, TRUNK_HEIGHT - 1, 0))).is_true()
	assert_bool(cells.has(BASE + Vector3i(1, TRUNK_HEIGHT - 2, 0))).is_false()

func test_a_species_without_a_canopy_is_only_a_trunk() -> void:
	assert_array(_draw_and_get_cells(_species(TreeSpecies.Canopy.NONE), TRUNK_HEIGHT)).has_size(TRUNK_HEIGHT)

func test_strands_hang_under_a_hanging_canopy() -> void:
	var cells: Array[Vector3i] = _draw_and_get_cells(_species(TreeSpecies.Canopy.HANGING), TRUNK_HEIGHT)
	for strand: Vector2i in TreePlacer.HANGING_STRANDS:
		assert_bool(cells.has(BASE + Vector3i(strand.x, TRUNK_HEIGHT - 5, strand.y))).append_failure_message(str(strand)).is_true()

func test_a_boulder_is_half_sunk_in_the_ground() -> void:
	var cells: Array[Vector3i] = _draw_and_get_cells(_species(TreeSpecies.Canopy.BOULDER), 2)
	assert_bool(cells.has(BASE + Vector3i.DOWN)).is_true()
	assert_bool(cells.has(BASE + Vector3i.UP)).is_true()

func test_a_fallen_trunk_lies_on_the_ground() -> void:
	for length: int in [4, 5]:
		var cells: Array[Vector3i] = _draw_and_get_cells(_species(TreeSpecies.Canopy.FALLEN), length)
		assert_array(cells).has_size(length)
		for cell: Vector3i in cells:
			assert_int(cell.y).is_equal(BASE.y)

static func _species(canopy: TreeSpecies.Canopy) -> TreeSpecies:
	var species: TreeSpecies = TreeSpecies.new()
	species.canopy = canopy
	species.log_block = BlockRegistry.get_type(BlockRegistry.LOG_ID)
	species.leaves_block = BlockRegistry.get_type(BlockRegistry.LEAVES_ID)
	return species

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
