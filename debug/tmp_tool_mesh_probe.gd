extends Node3D

func _ready() -> void:
	var textures: Array[Texture2D] = []
	for path in ["res://items/stone_pickaxe.tres", "res://items/stone_axe.tres"]:
		textures.append(load(path).icon)
	for i in textures.size():
		var instance: MeshInstance3D = MeshInstance3D.new()
		instance.mesh = SpriteMesher.mesh_texture(textures[i])
		instance.position = Vector3(i * 1.3 - 0.65, 0, 0)
		instance.rotation_degrees = Vector3(-25, 55, 0)
		add_child(instance)

	var camera: Camera3D = Camera3D.new()
	camera.position = Vector3(0, 0, 2)
	add_child(camera)
	var light: DirectionalLight3D = DirectionalLight3D.new()
	light.rotation_degrees = Vector3(-40, 30, 0)
	add_child(light)
	var environment: WorldEnvironment = WorldEnvironment.new()
	environment.environment = Environment.new()
	environment.environment.background_mode = Environment.BG_COLOR
	environment.environment.background_color = Color(0.3, 0.4, 0.5)
	environment.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.environment.ambient_light_color = Color(0.5, 0.5, 0.5)
	add_child(environment)
