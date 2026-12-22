class_name BoulderMesher extends RefCounted
## The model of a resource node: one rock shape shared by every node, crystals per anchor type.
## Origin at the center of the model's base; the base covers the 2×2 footprint at y = GROUND_Y.

const ROCK_MATERIAL: ShaderMaterial = preload("res://world/chunks/chunk_material.tres")
const ROCK_SEED: int = 11
const CRYSTAL_SEED: int = 23
const GROUND_Y: float = 0.5
const SECTORS: int = 8
## Rock vertices fade from AO level 0 at the base to 3 at this height: a contact shadow.
const CONTACT_SHADOW_HEIGHT: float = 0.8
const MAX_AO_LEVEL: float = 3.0
const CRYSTAL_SINK: float = 0.2
const CRYSTAL_SHOULDER: float = 0.65
const GOLDEN_ANGLE: float = 2.39996
const PURE_GLOW_ENERGY: float = 0.6

## The rock is a lathe: rings of SECTORS points, bottom to top, closed by an apex.
## radius = lerp(round_radius, the footprint's square, squareness), then jittered.
## The rings up to GROUND_Y never shrink below the square (jitter only pushes them out):
## the rock must cover the whole footprint at ground level, or the pit left by the bottom
## fillers shows.
const RINGS: Array[Dictionary] = [
	{ y = 0.0, round_radius = 0.0, squareness = 1.0, scale = 1.08, shift = Vector2.ZERO, covers_ground = true },
	{ y = GROUND_Y, round_radius = 0.0, squareness = 1.0, scale = 1.02, shift = Vector2.ZERO, covers_ground = true },
	{ y = 0.95, round_radius = 1.0, squareness = 0.6, scale = 1.0, shift = Vector2(-0.1, 0.05), covers_ground = false },
	{ y = 1.3, round_radius = 0.75, squareness = 0.2, scale = 1.0, shift = Vector2(0.05, -0.05), covers_ground = false },
]
## The lowest ring goes straight down to here, the bottom of the footprint. Usually underground;
## it fills the gap where the ground beside the node is lower.
const SKIRT_BOTTOM_Y: float = -0.5
const APEX: Vector3 = Vector3(0.15, 1.6, -0.1)
const RADIUS_JITTER: float = 0.1
const HEIGHT_JITTER: float = 0.07

const CRYSTAL_COUNTS: Dictionary[ResourceNodeType.Purity, int] = {
	ResourceNodeType.Purity.IMPURE: 2,
	ResourceNodeType.Purity.NORMAL: 4,
	ResourceNodeType.Purity.PURE: 7,
}

static var _meshes_by_id: Dictionary[int, ArrayMesh] = {}

static func mesh_boulder(block: BlockType) -> ArrayMesh:
	if not _meshes_by_id.has(block.id):
		_meshes_by_id[block.id] = _build(block.resource_node)
	return _meshes_by_id[block.id]

static func _build(node_type: ResourceNodeType) -> ArrayMesh:
	var mesh: ArrayMesh = ArrayMesh.new()
	var rock_triangles: PackedVector3Array = _rock_triangles()

	var rock: SurfaceTool = SurfaceTool.new()
	rock.begin(Mesh.PRIMITIVE_TRIANGLES)
	rock.set_material(ROCK_MATERIAL)
	for i: int in range(0, rock_triangles.size(), 3):
		var normal: Vector3 = (rock_triangles[i + 2] - rock_triangles[i]).cross(rock_triangles[i + 1] - rock_triangles[i]).normalized()
		for corner: int in 3:
			var point: Vector3 = rock_triangles[i + corner]
			rock.set_normal(normal)
			rock.set_uv(_planar_uv(point, normal))
			rock.set_uv2(Vector2(node_type.rock_layer, clampf(point.y / CONTACT_SHADOW_HEIGHT, 0.0, 1.0) * MAX_AO_LEVEL))
			rock.add_vertex(point)
	rock.commit(mesh)

	var crystals: SurfaceTool = SurfaceTool.new()
	crystals.begin(Mesh.PRIMITIVE_TRIANGLES)
	crystals.set_material(_crystal_material(node_type))
	var crystal_triangles: PackedVector3Array = _crystal_triangles(rock_triangles, CRYSTAL_COUNTS[node_type.purity])
	for i: int in range(0, crystal_triangles.size(), 3):
		var normal: Vector3 = (crystal_triangles[i + 2] - crystal_triangles[i]).cross(crystal_triangles[i + 1] - crystal_triangles[i]).normalized()
		for corner: int in 3:
			crystals.set_normal(normal)
			crystals.add_vertex(crystal_triangles[i + corner])
	crystals.commit(mesh)
	return mesh

## Triangles in Godot's front-face winding (clockwise seen from outside).
static func _rock_triangles() -> PackedVector3Array:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = ROCK_SEED
	var rings: Array[PackedVector3Array] = []
	for ring: Dictionary in RINGS:
		var points: PackedVector3Array = PackedVector3Array()
		for sector: int in SECTORS:
			var angle: float = TAU * sector / SECTORS
			var direction: Vector2 = Vector2(cos(angle), sin(angle))
			var radius: float = lerpf(ring.round_radius, _square_radius(direction), ring.squareness) * ring.scale
			var y: float = ring.y
			if ring.covers_ground:
				radius *= 1.0 + rng.randf_range(0.0, RADIUS_JITTER * 0.5)
			else:
				radius *= 1.0 + rng.randf_range(-RADIUS_JITTER, RADIUS_JITTER)
				y += rng.randf_range(-HEIGHT_JITTER, HEIGHT_JITTER)
			var horizontal: Vector2 = ring.shift + direction * radius
			points.append(Vector3(horizontal.x, y, horizontal.y))
		rings.append(points)

	var triangles: PackedVector3Array = PackedVector3Array()
	var skirt_drop: Vector3 = Vector3(0.0, SKIRT_BOTTOM_Y - RINGS[0].y, 0.0)
	for sector: int in SECTORS:
		var next: int = (sector + 1) % SECTORS
		_add_quad(triangles, rings[0][sector] + skirt_drop, rings[0][next] + skirt_drop, rings[0][next], rings[0][sector], _ring_center(0) + skirt_drop / 2.0)
	for ring: int in rings.size() - 1:
		var inside: Vector3 = _ring_center(ring).lerp(_ring_center(ring + 1), 0.5)
		for sector: int in SECTORS:
			var next: int = (sector + 1) % SECTORS
			_add_quad(triangles, rings[ring][sector], rings[ring][next], rings[ring + 1][next], rings[ring + 1][sector], inside)
	var top_inside: Vector3 = _ring_center(rings.size() - 1).lerp(APEX, 0.3)
	for sector: int in SECTORS:
		_add_triangle(triangles, rings[-1][sector], rings[-1][(sector + 1) % SECTORS], APEX, top_inside)
	return triangles

## How far the footprint's 2×2 square reaches in this direction from its center.
static func _square_radius(direction: Vector2) -> float:
	var half_size: float = NodeFootprint.SIZE.x / 2.0
	return half_size / maxf(absf(direction.x), absf(direction.y))

static func _ring_center(ring: int) -> Vector3:
	var shift: Vector2 = RINGS[ring].shift
	return Vector3(shift.x, RINGS[ring].y, shift.y)

## Each crystal: a square prism sunk into the rock, its top pulled to a point, tilted outwards.
## The same rng sequence for every purity, so a pure node has the crystals of a normal one plus more.
static func _crystal_triangles(rock_triangles: PackedVector3Array, count: int) -> PackedVector3Array:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = CRYSTAL_SEED
	var triangles: PackedVector3Array = PackedVector3Array()
	for i: int in count:
		var angle: float = i * GOLDEN_ANGLE + rng.randf_range(-0.3, 0.3)
		var radius: float = rng.randf_range(0.1, 0.6)
		var height: float = rng.randf_range(0.4, 0.65) * (1.0 - 0.04 * i)
		var half_width: float = rng.randf_range(0.05, 0.09)
		var yaw: float = rng.randf_range(0.0, TAU)
		var tilt: float = 0.15 + radius * 0.9 + rng.randf_range(-0.1, 0.1)

		var outward: Vector3 = Vector3(cos(angle), 0.0, sin(angle))
		var base: Vector3 = _surface_point(rock_triangles, outward * radius)
		var tilt_axis: Vector3 = Vector3.UP.cross(outward).normalized()
		var basis: Basis = Basis(tilt_axis, tilt) * Basis(Vector3.UP, yaw)

		var bottom: Array[Vector3] = []
		var shoulder: Array[Vector3] = []
		for corner: Vector2 in [Vector2(-1, -1), Vector2(1, -1), Vector2(1, 1), Vector2(-1, 1)]:
			var offset: Vector3 = Vector3(corner.x * half_width, 0.0, corner.y * half_width)
			bottom.append(base + basis * (offset + Vector3(0.0, -CRYSTAL_SINK, 0.0)))
			shoulder.append(base + basis * (offset + Vector3(0.0, height * CRYSTAL_SHOULDER, 0.0)))
		var tip: Vector3 = base + basis * Vector3(0.0, height, 0.0)
		var inside: Vector3 = base + basis * Vector3(0.0, height * 0.4, 0.0)
		for side: int in 4:
			var next: int = (side + 1) % 4
			_add_quad(triangles, bottom[side], bottom[next], shoulder[next], shoulder[side], inside)
			_add_triangle(triangles, shoulder[side], shoulder[next], tip, inside)
	return triangles

## The highest point of the rock above (x, z), found by casting a ray down through its triangles.
static func _surface_point(rock_triangles: PackedVector3Array, horizontal: Vector3) -> Vector3:
	var from: Vector3 = Vector3(horizontal.x, 10.0, horizontal.z)
	var best: Vector3 = Vector3(horizontal.x, GROUND_Y, horizontal.z)
	for i: int in range(0, rock_triangles.size(), 3):
		var hit: Variant = Geometry3D.ray_intersects_triangle(from, Vector3.DOWN, rock_triangles[i], rock_triangles[i + 1], rock_triangles[i + 2])
		if hit != null and hit.y > best.y:
			best = hit
	return best

static func _add_quad(triangles: PackedVector3Array, a: Vector3, b: Vector3, c: Vector3, d: Vector3, inside: Vector3) -> void:
	_add_triangle(triangles, a, b, c, inside)
	_add_triangle(triangles, a, c, d, inside)

static func _add_triangle(triangles: PackedVector3Array, a: Vector3, b: Vector3, c: Vector3, inside: Vector3) -> void:
	var outward: Vector3 = (a + b + c) / 3.0 - inside
	if (b - a).cross(c - a).dot(outward) > 0.0:
		triangles.append_array([a, c, b])
	else:
		triangles.append_array([a, b, c])

## In meters, 1 UV unit per meter: the same texel size as the blocks. Projected on the plane
## the face looks at most.
static func _planar_uv(point: Vector3, normal: Vector3) -> Vector2:
	var axis: Vector3 = normal.abs()
	if axis.y >= axis.x and axis.y >= axis.z:
		return Vector2(point.x, point.z)
	if axis.x >= axis.z:
		return Vector2(point.z, -point.y)
	return Vector2(point.x, -point.y)

static func _crystal_material(node_type: ResourceNodeType) -> StandardMaterial3D:
	var material: StandardMaterial3D = StandardMaterial3D.new()
	material.albedo_color = node_type.crystal_color
	material.roughness = 0.3
	if node_type.purity == ResourceNodeType.Purity.PURE:
		material.emission_enabled = true
		material.emission = node_type.crystal_color
		material.emission_energy_multiplier = PURE_GLOW_ENERGY
	return material
