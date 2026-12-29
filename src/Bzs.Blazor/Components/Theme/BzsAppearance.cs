namespace Bzs.Blazor;

/// <summary>Relative dimensions within a density.</summary>
public enum BzsSize
{
    /// <summary>Extra small.</summary>
    ExtraSmall,
    /// <summary>Small.</summary>
    Small,
    /// <summary>Medium.</summary>
    Medium,
    /// <summary>Large.</summary>
    Large,
    /// <summary>Extra large.</summary>
    ExtraLarge,
}

/// <summary>Corner geometry independent of control height.</summary>
public enum BzsShape
{
    /// <summary>Small.</summary>
    Small,
    /// <summary>Medium.</summary>
    Medium,
    /// <summary>Large.</summary>
    Large,
    /// <summary>Extra large.</summary>
    ExtraLarge,
    /// <summary>Pill.</summary>
    Pill,
    /// <summary>Circle.</summary>
    Circle,
}

/// <summary>Semantic intent independent of visual treatment.</summary>
public enum BzsColor
{
    /// <summary>Primary.</summary>
    Primary,
    /// <summary>Neutral.</summary>
    Neutral,
    /// <summary>Success.</summary>
    Success,
    /// <summary>Warning.</summary>
    Warning,
    /// <summary>Error.</summary>
    Error,
    /// <summary>Info.</summary>
    Info,
}

/// <summary>Meaning shared by messages, notifications and toasts.</summary>
public enum BzsSeverity
{
    /// <summary>Information.</summary>
    Information,
    /// <summary>Success.</summary>
    Success,
    /// <summary>Warning.</summary>
    Warning,
    /// <summary>Error.</summary>
    Error,
}

/// <summary>Whether a surface can reveal the scene behind it.</summary>
public enum BzsMaterial
{
    /// <summary>Glass.</summary>
    Glass,
    /// <summary>Solid.</summary>
    Solid,
}

/// <summary>Preferred appearance when glass is enabled.</summary>
public enum BzsGlassQuality
{
    /// <summary>Basic.</summary>
    Basic,
    /// <summary>Advanced.</summary>
    Advanced,
    /// <summary>Optical.</summary>
    Optical,
}

/// <summary>Interaction feedback, subject to reduced motion preferences.</summary>
public enum BzsMotion
{
    /// <summary>Smooth.</summary>
    Smooth,
    /// <summary>Spring.</summary>
    Spring,
    /// <summary>Off.</summary>
    Off,
}
