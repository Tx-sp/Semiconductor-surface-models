namespace SurfaceModels.Core.Models;

// A model that cannot be read or fails a check; the message names the field and, when loaded from disk, the file.
public class ModelException(string message, Exception? inner = null) : Exception(message, inner);
