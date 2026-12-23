@tool
class_name ForagePlacer extends RefCounted
## At most one patch per CELL_SIZE² cell. It replaces the biome's own ground plants there.

const CELL_SIZE: int = 24
const MAX_PATCH_RADIUS: int = 8
const KINDS_DIR: String = "res://world/generation/features/forage/data"
const _SALT: int = 0xf0a6

class Patch:
	var kind: ForageKind
	var center: Vector2i

static var kinds: Array[ForageKind]

var _seed: int
var _shape: TerrainShape
var _patches: PlanCache = PlanCache.new(128, _plan_patch)

static func _static_init() -> void:
	var files: Array = Array(ResourceLoader.list_directory(KINDS_DIR)).filter(func(file: String) -> bool: return file.ends_with(".tres"))
	files.sort()
	kinds.assign(files.map(func(file: String) -> Resource: return load(KINDS_DIR.path_join(file))))

func _init(noise_seed: int, shape: TerrainShape) -> void:
	_seed = noise_seed
	_shape = shape

## Block id by column index (see ColumnPlan), added to plan.ground_plants.
func add_patches_to(plan: ColumnPlan) -> void:
	var margin: Vector2i = Vector2i.ONE * (MAX_PATCH_RADIUS + ChunkData.PAD_SIZE)
	var first_cell: Vector2i = Vector2i((Vector2(plan.start - margin) / CELL_SIZE).floor())
	var last_cell: Vector2i = Vector2i((Vector2(plan.start + Vector2i.ONE * ChunkData.CHUNK_SIZE + margin) / CELL_SIZE).floor())
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var patch: Patch = _patches.get_plan(Vector2i(cell_x, cell_z))
			if patch.kind:
				_add_patch(plan, patch)

func _add_patch(plan: ColumnPlan, patch: Patch) -> void:
	var radius: int = patch.kind.patch_radius
	var first: Vector2i = (patch.center - Vector2i.ONE * radius - plan.start).clampi(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	var last: Vector2i = (patch.center + Vector2i.ONE * radius - plan.start).clampi(-ChunkData.PAD_SIZE - 1, ChunkData.CHUNK_SIZE)
	for local_z: int in range(first.y, last.y + 1):
		for local_x: int in range(first.x, last.x + 1):
			var block: Vector2i = plan.start + Vector2i(local_x, local_z)
			var from_center: float = Vector2(block - patch.center).length() / radius
			var roll: float = HashRandom.get_fraction(hash(Vector4i(block.x, block.y, _seed, _SALT)))
			# Thins out slowly, then faster towards the edge. Negative, so nothing, in the corners.
			var density_here: float = patch.kind.density * (1.0 - from_center ** 2)
			if roll < density_here:
				plan.ground_plants[ColumnPlan.to_index(local_x, local_z)] = patch.kind.block.id

func _plan_patch(cell: Vector2i) -> Patch:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector4i(cell.x, cell.y, _seed, _SALT))
	var patch: Patch = Patch.new()
	patch.center = cell * CELL_SIZE + Vector2i(rng.randi_range(0, CELL_SIZE - 1), rng.randi_range(0, CELL_SIZE - 1))
	var biome_name: String = _shape.get_biome(patch.center.x, patch.center.y).name
	var roll: float = rng.randf()
	for kind: ForageKind in kinds:
		if not kind.biomes.has(biome_name):
			continue
		roll -= kind.patch_chance
		if roll < 0.0:
			patch.kind = kind
			break
	return patch
