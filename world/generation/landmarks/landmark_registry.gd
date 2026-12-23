@tool
class_name LandmarkRegistry extends Object

static var base_dir: String = "res://world/generation/landmarks/data"

static var landmarks: Array[Landmark]

static func _static_init() -> void:
	landmarks = []
	var files: Array = Array(ResourceLoader.list_directory(base_dir)).filter(func(file: String) -> bool: return file.ends_with(".tres"))
	files.sort()
	landmarks.assign(files.map(func(file: String) -> Resource: return ResourceLoader.load(base_dir.path_join(file))))
