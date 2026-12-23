@tool
class_name TreePlacer extends RefCounted
## At most one tree per CELL_SIZE² cell of columns. Its spot and size depend on the seed and the
## cell only, so every chunk a tree reaches draws the same tree.

const CELL_SIZE: int = 8
const MAX_CANOPY_RADIUS: int = 3
## Above the surface, canopy included.
const MAX_HEIGHT: int = 16
## Sideways from the base, in blocks.
const MAX_SPREAD: int = MAX_CANOPY_RADIUS
## How far from its column a tree can write into a chunk's data, padding included.
const REACH: int = ChunkData.PAD_SIZE + MAX_SPREAD
const NODE_CLEARANCE: int = 3
## Where leaves hang from the canopy, seen from above.
const HANGING_STRANDS: Array[Vector2i] = [Vector2i(3, 1), Vector2i(-3, 0), Vector2i(1, -3), Vector2i(-1, 3)]

class TreePlan:
	var base: Vector3i
	var species: TreeSpecies
	var trunk_height: int

	func _init(tree_base: Vector3i, tree_species: TreeSpecies, tree_trunk_height: int) -> void:
		base = tree_base
		species = tree_species
		trunk_height = tree_trunk_height

var _seed: int
var _shape: TerrainShape

func _init(noise_seed: int, shape: TerrainShape) -> void:
	_seed = noise_seed
	_shape = shape

func plan_trees_near_chunk(chunk_corner: Vector2i, nearby_nodes: Array[NodePlacer.NodePlan]) -> Array[TreePlan]:
	var trees: Array[TreePlan] = []
	var first_cell: Vector2i = _get_cell(chunk_corner - Vector2i.ONE * REACH)
	var last_cell: Vector2i = _get_cell(chunk_corner + Vector2i.ONE * (ChunkData.CHUNK_SIZE - 1 + REACH))
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var tree: TreePlan = _plan(Vector2i(cell_x, cell_z))
			if tree and not _is_near_node(tree, nearby_nodes):
				trees.append(tree)
	return trees

func draw(canvas: ChunkCanvas, chunk_start: Vector3i, trees: Array[TreePlan]) -> void:
	for tree: TreePlan in trees:
		_draw_tree(canvas, tree.base - chunk_start, tree.species, tree.trunk_height)

func _get_cell(column: Vector2i) -> Vector2i:
	return Vector2i(floori(column.x / float(CELL_SIZE)), floori(column.y / float(CELL_SIZE)))

func _plan(cell: Vector2i) -> TreePlan:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector3i(cell.x, cell.y, _seed))
	# Every roll is made, tree or not: the draws must not shift from one cell to the next.
	var roll: float = rng.randf()
	var offset_x: int = rng.randi_range(0, CELL_SIZE - 1)
	var offset_z: int = rng.randi_range(0, CELL_SIZE - 1)
	var species_roll: int = rng.randi()
	var height_roll: float = rng.randf()

	var column: Vector2i = cell * CELL_SIZE + Vector2i(offset_x, offset_z)
	var biome: BiomeDefinition = _shape.get_biome(column.x, column.y)
	if roll >= biome.tree_density:
		return null
	var base: Vector3i = Vector3i(column.x, _shape.get_surface_height(column.x, column.y), column.y)
	if base.y <= Terrain.WATER_LEVEL or not biome.allows_tree_at(base.y):
		return null
	var species: TreeSpecies = biome.tree_species[species_roll % biome.tree_species.size()]
	var trunk_height: int = roundi(lerpf(species.min_trunk_height, species.max_trunk_height, height_roll))
	return TreePlan.new(base, species, trunk_height)

func _is_near_node(tree: TreePlan, nearby_nodes: Array[NodePlacer.NodePlan]) -> bool:
	for node: NodePlacer.NodePlan in nearby_nodes:
		if node.is_footprint_within(NODE_CLEARANCE, Vector2i(tree.base.x, tree.base.z)):
			return true
	return false

func _draw_tree(canvas: ChunkCanvas, local_base: Vector3i, species: TreeSpecies, trunk_height: int) -> void:
	var is_above_chunk: bool = local_base.y >= ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE
	var is_below_chunk: bool = local_base.y + MAX_HEIGHT < -ChunkData.PAD_SIZE
	if is_above_chunk or is_below_chunk:
		return
	_draw_trunk(canvas, local_base, trunk_height, species.log_block.id)
	_draw_canopy(canvas, local_base + Vector3i.UP * trunk_height, species, trunk_height)

func _draw_trunk(canvas: ChunkCanvas, local_base: Vector3i, length: int, log_id: int) -> void:
	for index: int in length:
		canvas.put_over_air(local_base + Vector3i.UP * index, log_id)

## top: just above the trunk. The shapes are described in TreeSpecies.Canopy.
func _draw_canopy(canvas: ChunkCanvas, top: Vector3i, species: TreeSpecies, trunk_height: int) -> void:
	var leaves_id: int = species.leaves_block.id
	match species.canopy:
		TreeSpecies.Canopy.ROUND:
			_draw_leaf_square(canvas, top + Vector3i.DOWN * 2, 2, leaves_id)
			_draw_leaf_square(canvas, top + Vector3i.DOWN, 2, leaves_id)
			_draw_leaf_square(canvas, top, 1, leaves_id)
		TreeSpecies.Canopy.CONE:
			_draw_cone_canopy(canvas, top, trunk_height, leaves_id)
		TreeSpecies.Canopy.COLUMN:
			_draw_leaf_disc(canvas, top + Vector3i.UP, 0, leaves_id)
			_draw_leaf_disc(canvas, top, 1, leaves_id)
			for layers_down: int in range(1, trunk_height - 3):
				_draw_leaf_disc(canvas, top + Vector3i.DOWN * layers_down, 2, leaves_id)
		TreeSpecies.Canopy.FLAT:
			_draw_leaf_disc(canvas, top + Vector3i.DOWN, MAX_CANOPY_RADIUS, leaves_id)
			_draw_leaf_disc(canvas, top, 1, leaves_id)
		TreeSpecies.Canopy.HANGING:
			_draw_hanging_canopy(canvas, top, trunk_height, leaves_id)

func _draw_cone_canopy(canvas: ChunkCanvas, top: Vector3i, trunk_height: int, leaves_id: int) -> void:
	_draw_leaf_disc(canvas, top + Vector3i.UP, 0, leaves_id)
	for layers_down: int in trunk_height - 1:
		# Radius 0 1 2, 1 2 3, 2 3 3...: two steps out, one step back, the ragged outline of a fir.
		@warning_ignore("integer_division")
		var radius: int = mini(layers_down / 3 + layers_down % 3, MAX_CANOPY_RADIUS)
		_draw_leaf_disc(canvas, top + Vector3i.DOWN * layers_down, radius, leaves_id)

func _draw_hanging_canopy(canvas: ChunkCanvas, top: Vector3i, trunk_height: int, leaves_id: int) -> void:
	_draw_leaf_disc(canvas, top + Vector3i.DOWN * 2, MAX_CANOPY_RADIUS, leaves_id)
	_draw_leaf_disc(canvas, top + Vector3i.DOWN, MAX_CANOPY_RADIUS, leaves_id)
	_draw_leaf_disc(canvas, top, 2, leaves_id)
	for strand: Vector2i in HANGING_STRANDS:
		# 3 to 5 blocks, so that the strands of a tree don't all end at the same height.
		var strand_length: int = 3 + posmod(strand.x + trunk_height, 3)
		for block_index: int in strand_length:
			canvas.put_over_air(top + Vector3i(strand.x, -3 - block_index, strand.y), leaves_id)

func _draw_leaf_square(canvas: ChunkCanvas, local_center: Vector3i, radius: int, leaves_id: int) -> void:
	for z: int in range(-radius, radius + 1):
		for x: int in range(-radius, radius + 1):
			canvas.put_over_air(local_center + Vector3i(x, 0, z), leaves_id)

## A square without its corners.
func _draw_leaf_disc(canvas: ChunkCanvas, local_center: Vector3i, radius: int, leaves_id: int) -> void:
	for z: int in range(-radius, radius + 1):
		for x: int in range(-radius, radius + 1):
			if radius == 0 or absi(x) + absi(z) < radius * 2:
				canvas.put_over_air(local_center + Vector3i(x, 0, z), leaves_id)
