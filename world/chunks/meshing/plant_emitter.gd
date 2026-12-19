@tool
class_name PlantEmitter extends SurfaceEmitter
## CROSS blocks: two quads crossed in an X, with a random texture, offset, height and twist per
## block. UV2: x = texture layer, y = random 0..1 per plant (wind phase).

const HALF_WIDTH: float = 0.6
const MAX_OFFSET: float = 0.2
const MIN_HEIGHT: float = 0.7
const MAX_HEIGHT: float = 1.0
const MAX_TWIST: float = PI / 8.0

## The random look comes from the world position, not the local one: otherwise every chunk
## would repeat the same pattern.
var _chunk_origin: Vector3i
var _corners: PackedVector3Array = PackedVector3Array([Vector3.ZERO, Vector3.ZERO, Vector3.ZERO, Vector3.ZERO])

func _init(chunk_position: Vector3i) -> void:
	_chunk_origin = chunk_position * ChunkData.CHUNK_SIZE

func add_plant(local: Vector3i, block_id: int) -> void:
	var random: int = hash(_chunk_origin + local)
	var layers: PackedInt32Array = BlockRegistry.get_plant_layers(block_id)
	var layer: int = layers[random % layers.size()]
	var offset_x: float = _random_signed(random, 4) * MAX_OFFSET
	var offset_z: float = _random_signed(random, 12) * MAX_OFFSET
	var height: float = lerpf(MIN_HEIGHT, MAX_HEIGHT, _random_unit(random, 20))
	var twist: float = _random_signed(random, 28) * MAX_TWIST
	var phase: float = _random_unit(random, 36)

	var base_center: Vector3 = Vector3(local) + Vector3(0.5 + offset_x, 0.0, 0.5 + offset_z)
	var up: Vector3 = Vector3(0.0, height, 0.0)
	for quad: int in 2:
		var angle: float = PI / 4.0 + twist + quad * PI / 2.0
		var half_width: Vector3 = Vector3(cos(angle), 0.0, sin(angle)) * HALF_WIDTH
		_corners[0] = base_center - half_width
		_corners[1] = base_center - half_width + up
		_corners[2] = base_center + half_width + up
		_corners[3] = base_center + half_width
		for corner: int in CubeFaces.TRIANGLES_DIAGONAL_02:
			_vertices.append(_corners[corner])
			# Up, not the quad's own normal: lit like the ground under it, from every side.
			_normals.append(Vector3.UP)
			_uvs.append(CubeFaces.CORNER_UVS[corner])
			_uvs2.append(Vector2(layer, phase))

## 0..1 from 8 bits of a hash.
static func _random_unit(random: int, shift: int) -> float:
	return ((random >> shift) & 0xFF) / 255.0

## -1..1 from 8 bits of a hash.
static func _random_signed(random: int, shift: int) -> float:
	return (_random_unit(random, shift) - 0.5) * 2.0
