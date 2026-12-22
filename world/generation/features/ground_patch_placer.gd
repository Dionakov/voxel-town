@tool
class_name GroundPatchPlacer extends RefCounted
## Patches where the ground is made of something else than the biome's surface block. Nothing small
## grows there.

const FREQUENCY: float = 0.045

var _noise: FastNoiseLite = FastNoiseLite.new()

func _init(noise_seed: int) -> void:
	_noise.seed = noise_seed - 5
	_noise.frequency = FREQUENCY
	_noise.fractal_octaves = 2

## Block id by column index (see ColumnPlan).
func plan_patches(plan: ColumnPlan) -> Dictionary[int, int]:
	var patches: Dictionary[int, int] = {}
	var biome_id: int = -1
	var biome: BiomeDefinition
	for index: int in plan.biome_ids.size():
		if plan.biome_ids[index] != biome_id:
			biome_id = plan.biome_ids[index]
			biome = BiomeRegistry.get_biome(biome_id)
		if biome.patch_block == null or plan.heights[index] <= RiverCarver.WATER_LEVEL:
			continue
		var block: Vector2i = plan.to_block(index)
		if _noise.get_noise_2d(block.x, block.y) > biome.patch_threshold:
			patches[index] = biome.patch_block.id
	return patches

func draw(canvas: ChunkCanvas, chunk_start_y: int, plan: ColumnPlan) -> void:
	for index: int in plan.ground_patches:
		var local_y: int = plan.heights[index] - 1 - chunk_start_y
		if local_y == clampi(local_y, -ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE):
			var column: Vector2i = ColumnPlan.to_local(index)
			canvas.replace_rock(Vector3i(column.x, local_y, column.y), plan.ground_patches[index])
