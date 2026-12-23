@tool
class_name HashRandom
## Random numbers taken from a hash, for choices made block by block: hashing a position always
## gives the same number, without creating and seeding a RandomNumberGenerator for each block.
## The bits of a hash are all random, so any few of them make a random whole number. Dividing it
## by the size of its range brings it between 0 and 1.

## 0 to 1, 1 excluded, from the lowest 16 bits.
static func get_fraction(hash_value: int) -> float:
	return (hash_value & 0xFFFF) / 65536.0

## 0 to 1, 1 included, from 8 bits. Each byte_index (0 to 3) gives an independent number, so one
## hash is enough for several choices.
static func get_byte_fraction(hash_value: int, byte_index: int) -> float:
	return ((hash_value >> (byte_index * 8)) & 0xFF) / 255.0
