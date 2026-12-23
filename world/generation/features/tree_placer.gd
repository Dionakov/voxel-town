@tool
class_name TreePlacer extends RefCounted
## At most one tree per CELL_SIZE² cell of columns. Its spot and size depend on the seed and the
## cell only, so every chunk a tree reaches draws the same tree.

const CELL_SIZE: int = 8
## Above the surface, canopy included.
const MAX_HEIGHT: int = 7
## Sideways from the base, in blocks.
const MAX_SPREAD: int = 2
## How far from its column a tree can write into a chunk's data, padding included.
const REACH: int = ChunkData.PAD_SIZE + MAX_SPREAD
const NODE_CLEARANCE: int = 3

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
	_draw_canopy(canvas, local_base + Vector3i.UP * trunk_height, species.leaves_block.id)

func _draw_trunk(canvas: ChunkCanvas, local_base: Vector3i, length: int, log_id: int) -> void:
	for index: int in length:
		canvas.put_over_air(local_base + Vector3i.UP * index, log_id)

## top: just above the trunk.
func _draw_canopy(canvas: ChunkCanvas, top: Vector3i, leaves_id: int) -> void:
	_draw_leaf_square(canvas, top + Vector3i.DOWN * 2, 2, leaves_id)
	_draw_leaf_square(canvas, top + Vector3i.DOWN, 2, leaves_id)
	_draw_leaf_square(canvas, top, 1, leaves_id)

func _draw_leaf_square(canvas: ChunkCanvas, local_center: Vector3i, radius: int, leaves_id: int) -> void:
	for z: int in range(-radius, radius + 1):
		for x: int in range(-radius, radius + 1):
			canvas.put_over_air(local_center + Vector3i(x, 0, z), leaves_id)
