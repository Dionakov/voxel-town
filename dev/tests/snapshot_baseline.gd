extends RefCounted
## A JSON file of case name -> hash, committed next to its test.
## UPDATE_SNAPSHOTS=1 (make snapshots) rewrites it instead of comparing.


## The cases whose hash differs from the baseline, or that only one side has. Empty when all match.
static func mismatches(path: String, hashes: Dictionary) -> Array[String]:
	if OS.get_environment("UPDATE_SNAPSHOTS") == "1":
		var file: FileAccess = FileAccess.open(path, FileAccess.WRITE)
		file.store_string(JSON.stringify(hashes, "\t", true) + "\n")
		print("Snapshot baseline recorded: %s (%d cases)" % [path, hashes.size()])
		return []
	if not FileAccess.file_exists(path):
		return ["no baseline at %s, record one with: make snapshots" % path]
	var baseline: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(path))
	var result: Array[String] = []
	for key: String in hashes:
		if not baseline.has(key):
			result.append("%s (not in the baseline)" % key)
		elif baseline[key] != hashes[key]:
			result.append(key)
	for key: String in baseline:
		if not hashes.has(key):
			result.append("%s (in the baseline, no longer generated)" % key)
	return result
