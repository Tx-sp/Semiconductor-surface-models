namespace SurfaceModels.Core.Recipes;

/// <summary>A recipe that cannot be read or fails a check; the message names the field and, when loaded from disk, the file.</summary>
public class RecipeException(string message, Exception? inner = null) : Exception(message, inner);
