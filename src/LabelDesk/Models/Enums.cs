namespace LabelDesk.Models;

public enum LabelFieldRole
{
    Product,
    PrintVariable,
    TypeConstant,
    Dynamic
}

public enum FieldDataType
{
    String,
    Number,
    Date,
    Barcode
}

public enum LabelTextAlignment
{
    Left,
    Center,
    Right
}

public enum LabelVerticalAlignment
{
    Top,
    Center,
    Bottom,
    SpaceBetween,
    SpaceAround,
    SpaceEvenly
}

/// <summary>How columns are distributed inside the row band (CSS justify-content style).</summary>
public enum RowJustify
{
    /// <summary>Equal columns stretch across the band (default).</summary>
    Fill,
    Start,
    Center,
    End,
    SpaceBetween,
    SpaceAround,
    SpaceEvenly
}

public enum LayoutElementKind
{
    Text,
    Barcode
}

public enum PrintStatus
{
    Success,
    Failed,
    Cancelled,
    Printing,
    Queued
}

public enum AppThemeMode
{
    Auto,
    Light,
    Dark
}

public enum StorageMode
{
    LocalFiles,
    Database
}

public enum BarcodeSymbology
{
    Unknown,
    Ean13,
    Code128
}

public enum BarcodeInputMode
{
    Scanner,
    Keyboard
}

public enum PrinterEngineType
{
    ZplRaw,
    StandardDocument
}
