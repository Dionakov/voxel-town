extends Node3D
## Every node type side by side, rows by resource, columns by purity (impure, normal, pure).
## The flat ground stands where the terrain's surface would be.

const SPACING: int = 4

func _ready() -> void:
	var kinds: Array[StringName] = []
	for type: BlockType in BlockRegistry.block_types:
		if type.resource_node == null:
			continue
		if not type.resource_node.kind in kinds:
			kinds.append(type.resource_node.kind)
		var column: int = type.resource_node.purity
		var row: int = kinds.find(type.resource_node.kind)
		var local_anchor: Vector3i = Vector3i((column - 1) * SPACING - 1, -1, -row * SPACING)
		add_child(Boulder.new(Vector3i(type.id, 0, 0), local_anchor, type))
	add_child(_ground())
	add_child(_sun())
	add_child(_environment())
	var camera: Camera3D = Camera3D.new()
	camera.position = Vector3(0, 6, 6)
	add_child(camera)
	camera.look_at(Vector3(0, 0, -5))

func _ground() -> MeshInstance3D:
	var plane: PlaneMesh = PlaneMesh.new()
	plane.size = Vector2(40, 40)
	var material: StandardMaterial3D = StandardMaterial3D.new()
	material.albedo_color = Color(0.2, 0.6, 0.4)
	plane.material = material
	var ground: MeshInstance3D = MeshInstance3D.new()
	ground.mesh = plane
	return ground

func _sun() -> DirectionalLight3D:
	var sun: DirectionalLight3D = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-50, 30, 0)
	sun.shadow_enabled = true
	return sun

func _environment() -> WorldEnvironment:
	var environment: Environment = Environment.new()
	environment.background_mode = Environment.BG_COLOR
	environment.background_color = Color(0.35, 0.5, 0.8)
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.6, 0.7, 0.9)
	var world_environment: WorldEnvironment = WorldEnvironment.new()
	world_environment.environment = environment
	return world_environment
