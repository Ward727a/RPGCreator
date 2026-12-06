// RPG Creator - Open-source RPG Engine.
// (c) 2026 Ward
// 
// This file is part of RPG Creator and is distributed under the Apache 2.0 License.
// You are free to use, modify, and distribute this file under the terms of the Apache 2.0 License.
// See LICENSE for details.
// 
// ---
// 
// Ce fichier fait partie de RPG Creator et est distribué sous licence Apache 2.0.
// Vous êtes libre de l'utiliser, de le modifier et de le distribuer sous les termes de la licence Apache 2.0.
// Voir LICENSE pour plus de détails.
// 
// Contact:
// => Mail: Ward727a@gmail.com
//    Please use this object: "RPG Creator [YourObject]"
// => Discord: ward727
// 
// For urgent inquiries, sending both an email and a message on Discord is highly recommended for a quicker response.

using FontStashSharp;
using RPGCreator.SDK.Services.RuntimeService;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.RuntimeLib.GameUI;

[EngineService(typeof(IFontService))]
public class FontService : IFontService
{
    private readonly Dictionary<string, (FontStashSharp.FontSystem FontSystem, string Path)> _loadedFonts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Name, float Size), IRpgFont> _fontCache = new();
    
    public FontService()
    {
        // Pre-load default Arial font if available on the system
        const string defaultArialPath = @"C:/Windows/Fonts/arial.ttf";
        if (File.Exists(defaultArialPath))
        {
            LoadFont(defaultArialPath, "Arial");
        }
    }
    
    public void LoadFont(string fontPath, string fontName)
    {
        fontName = fontName.Trim();
        if (_loadedFonts.ContainsKey(fontName))
            return;

        if (!File.Exists(fontPath))
            throw new FileNotFoundException($"Font file not found at path: {fontPath}");

        var fontSystem = new FontSystem();
        fontSystem.AddFont(File.ReadAllBytes(fontPath));
        _loadedFonts[fontName] = (fontSystem, fontPath);
    }

    public void UnloadFont(string fontName)
    {
        _loadedFonts.Remove(fontName.Trim());
    }

    public Result<IRpgFont> GetFont(string fontName, float fontSize = 16f)
    {
        fontName = fontName.Trim();
        var key = (fontName.ToLowerInvariant(), fontSize);

        if (_fontCache.TryGetValue(key, out var cached))
            return Result<IRpgFont>.Ok(cached);

        if (!_loadedFonts.TryGetValue(fontName, out var fontData))
            return Result<IRpgFont>.Fail($"Font not found: {fontName}");

        var rpgFont = new RpgFont(fontName, fontData.Path, fontData.FontSystem.GetFont(fontSize));
        _fontCache[key] = rpgFont;
        return Result<IRpgFont>.Ok(rpgFont);
    }
}