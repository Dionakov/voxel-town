@tool
class_name TreePlacer extends RefCounted
## At most one tree per CELL_SIZE² cell of columns. Its spot and size depend on the seed and the
## cell only, so every chunk a tree reaches draws the same tree.

const CELL_SIZE: int = 8
const MAX_CANOPY_RADIUS: int = 3
## Above the surface, canopy included.
const MAX_HEIGHT: int = 16
## How far from its column a tree can write into a chunk's data, padding included.
const REACH: int = ChunkData.PAD_SIZE + MAX_CANOPY_RADIUS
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

func plan_trees_near_chunk(chunk_corner: Vector2i, nearby_nodes: Array[NodePlacer.NodePlan], caves: Array[CavePlacer.Bubble] = [], landmarks: Array[LandmarkPlan] = []) -> Array[TreePlan]:
	var trees: Array[TreePlan] = []
	var first_cell: Vector2i = _get_cell(chunk_corner - Vector2i.ONE * REACH)
	var last_cell: Vector2i = _get_cell(chunk_corner + Vector2i.ONE * (ChunkData.CHUNK_SIZE - 1 + REACH))
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var tree: TreePlan = _plan(Vector2i(cell_x, cell_z))
			if tree == null or _is_near_node(tree, nearby_nodes) or CavePlacer.is_dug(tree.base + Vector3i.DOWN, caves):
				continue
			if not landmarks.any(func(landmark: LandmarkPlan) -> bool: return landmark.is_near(Vector2i(tree.base.x, tree.base.z))):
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
	if base.y <= RiverCarver.WATER_LEVEL or not biome.allows_tree_at(base.y):
		return null
	var species: TreeSpecies = biome.tree_species[species_roll % biome.tree_species.size()]
	var trunk_height: int = roundi(lerpf(species.min_trunk_height, species.max_trunk_height, height_roll))
	if species.canopy == TreeSpecies.Canopy.FALLEN and not _is_level(base, _get_fallen_step(trunk_height), trunk_height):
		return null
	return TreePlan.new(base, species, trunk_height)

## Even trunks lie along x, odd ones along z.
static func _get_fallen_step(trunk_height: int) -> Vector3i:
	return Vector3i.RIGHT if trunk_height % 2 == 0 else Vector3i.BACK

func _is_level(base: Vector3i, step: Vector3i, length: int) -> bool:
	return range(1, length).all(func(index: int) -> bool:
		return _shape.get_surface_height(base.x + step.x * index, base.z + step.z * index) == base.y)

func _is_near_node(tree: TreePlan, nearby_nodes: Array[NodePlacer.NodePlan]) -> bool:
	for node: NodePlacer.NodePlan in nearby_nodes:
		if node.is_footprint_within(NODE_CLEARANCE, Vector2i(tree.base.x, tree.base.z)):
			return true
	return false

func _draw_tree(canvas: ChunkCanvas, local_base: Vector3i, species: TreeSpecies, trunk_height: int) -> void:
	if local_base.y >= ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE or local_base.y + MAX_HEIGHT < -ChunkData.PAD_SIZE:
		return
	match species.canopy:
		TreeSpecies.Canopy.BOULDER:
			_draw_boulder(canvas, local_base, trunk_height, species.log_block.id)
			return
		TreeSpecies.Canopy.FALLEN:
			for step: int in trunk_height:
				canvas.put_over_air(local_base + _get_fallen_step(trunk_height) * step, species.log_block.id)
			return
	for y: int in trunk_height:
		canvas.put_over_air(local_base + Vector3i(0, y, 0), species.log_block.id)
	var top: Vector3i = local_base + Vector3i(0, trunk_height, 0)
	var leaves_id: int = species.leaves_block.id
	match species.canopy:
		TreeSpecies.Canopy.ROUND:
			_draw_leaf_square(canvas, top + Vector3i(0, -2, 0), 2, leaves_id)
			_draw_leaf_square(canvas, top + Vector3i(0, -1, 0), 2, leaves_id)
			_draw_leaf_square(canvas, top, 1, leaves_id)
		TreeSpecies.Canopy.CONE:
			_draw_leaf_disc(canvas, top + Vector3i(0, 1, 0), 0, leaves_id)
			for layers_down: int in trunk_height - 1:
				# Two steps out, one step back: the ragged outline of a fir.
				@warning_ignore("integer_division")
				var radius: int = mini(layers_down / 3 + layers_down % 3, MAX_CANOPY_RADIUS)
				_draw_leaf_disc(canvas, top + Vector3i(0, -layers_down, 0), radius, leaves_id)
		TreeSpecies.Canopy.COLUMN:
			_draw_leaf_disc(canvas, top + Vector3i(0, 1, 0), 0, leaves_id)
			_draw_leaf_disc(canvas, top, 1, leaves_id)
			for layers_down: int in range(1, trunk_height - 3):
				_draw_leaf_disc(canvas, top + Vector3i(0, -layers_down, 0), 2, leaves_id)
		TreeSpecies.Canopy.FLAT:
			_draw_leaf_disc(canvas, top + Vector3i(0, -1, 0), MAX_CANOPY_RADIUS, leaves_id)
			_draw_leaf_disc(canvas, top, 1, leaves_id)
		TreeSpecies.Canopy.HANGING:
			_draw_leaf_disc(canvas, top + Vector3i(0, -2, 0), MAX_CANOPY_RADIUS, leaves_id)
			_draw_leaf_disc(canvas, top + Vector3i(0, -1, 0), MAX_CANOPY_RADIUS, leaves_id)
			_draw_leaf_disc(canvas, top, 2, leaves_id)
			for strand: Vector2i in [Vector2i(3, 1), Vector2i(-3, 0), Vector2i(1, -3), Vector2i(-1, 3)]:
				for layers_down: int in range(3, 6 + posmod(strand.x + trunk_height, 3)):
					canvas.put_over_air(top + Vector3i(strand.x, -layers_down, strand.y), leaves_id)

func _draw_boulder(canvas: ChunkCanvas, local_base: Vector3i, size: int, block_id: int) -> void:
	var radius: float = size + 0.4
	for y: int in range(-size, size + 1):
		for z: int in range(-size, size + 1):
			for x: int in range(-size, size + 1):
				if Vector3(x, y * 1.3 + 0.6, z).length() < radius:
					canvas.put_over_air(local_base + Vector3i(x, y, z), block_id)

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
