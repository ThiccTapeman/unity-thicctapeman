# Saving files

I use `FileData` for the file and `ObjectData` for each object in it. The IDs need to be unique so you can load the objects in a different order

`LoadFromFile<T>` returns `null` if the file doesn't exist. If it does, it checks the IDs before calling `Load`
