class_name IconBaker extends Object
## Renders each block item's 3D mesh into its icon, once, at startup. Each item gets an off-screen
## SubViewport with its own world, transparent background and flat white ambient light, so the
## icon shows the block textures with the chunk shader's per-face shading and nothing else.

const ICON_SIZE: int = 128
## Classic 3/4 view: top, front (+Z) and right (+X) faces visible.
const CAMERA_ROTATION_DEGREES: Vector3 = Vector3(-30.0, 45.0, 0.0)
const CAMERA_DISTANCE: float = 3.0
## Vertical extent of a unit cube seen from CAMERA_ROTATION_DEGREES (~1.57), plus a margin.
const CAMERA_SIZE: float = 1.7

static func bake_block_icons(parent: Node) -> void:
	var environment: Environment = _create_environment()
	var viewports: Dictionary[ItemDefinition, SubViewport] = {}
	for item: ItemDefinition in ItemRegistry.items.values():
		if item.block and item.mesh:
			var viewport: SubViewport = _create_viewport(item.mesh, environment)
			parent.add_child(viewport)
			viewports[item] = viewport

	await RenderingServer.frame_post_draw

	for item: ItemDefinition in viewports:
		var viewport: SubViewport = viewports[item]
		item.icon = ImageTexture.create_from_image(viewport.get_texture().get_image())
		viewport.queue_free()

static func _create_viewport(mesh: Mesh, environment: Environment) -> SubViewport:
	var viewport: SubViewport = SubViewport.new()
	viewport.size = Vector2i(ICON_SIZE, ICON_SIZE)
	viewport.own_world_3d = true
	viewport.transparent_bg = true
	viewport.msaa_3d = Viewport.MSAA_4X
	viewport.render_target_update_mode = SubViewport.UPDATE_ONCE

	var instance: MeshInstance3D = MeshInstance3D.new()
	instance.mesh = mesh
	viewport.add_child(instance)

	var camera: Camera3D = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = CAMERA_SIZE
	camera.rotation_degrees = CAMERA_ROTATION_DEGREES
	camera.position = camera.basis.z * CAMERA_DISTANCE
	viewport.add_child(camera)

	var world_environment: WorldEnvironment = WorldEnvironment.new()
	world_environment.environment = environment
	viewport.add_child(world_environment)
	return viewport

static func _create_environment() -> Environment:
	var environment: Environment = Environment.new()
	environment.background_mode = Environment.BG_CLEAR_COLOR
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color.WHITE
	environment.ambient_light_energy = 1.0
	environment.reflected_light_source = Environment.REFLECTION_SOURCE_DISABLED
	environment.tonemap_mode = Environment.TONE_MAPPER_LINEAR
	return environment
