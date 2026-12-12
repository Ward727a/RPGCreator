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

using Microsoft.Xna.Framework.Graphics;
using RPGCreator.SDK.GameUI.Visual;
using RPGCreator.SDK.Resources;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.GameUI.Controls;

[EngineType("rpgc","gameUi_control","image_control")]
public class ImageControl : BaseControl
{
    private readonly IResourceManager _resourceManager;
    private readonly GraphicsDevice _graphicsDevice;

    private Ulid _imageResourceId = Ulid.Empty;
    private Texture2D? _loadedTexture;

    public override string DisplayControlName { get; set; } = "Image Control";
    public override string Description { get; set; } = "A control that displays an image or sprite resource.";
    public override URN Urn => _urnModule.ToUrnModule("rpgc").ToUrn("image_control");

    public EditableControlPropertyDescriptor<Ulid> ImageResourceIdProperty { get; private set; } = null!;
    public EditableControlPropertyDescriptor<Color> TintColorProperty { get; private set; } = null!;
    public EditableControlPropertyDescriptor<bool> PreserveAspectRatioProperty { get; private set; } = null!;

    public ImageControl(IResourceManager resourceManager, GraphicsDevice graphicsDevice)
    {
        _resourceManager = resourceManager;
        _graphicsDevice = graphicsDevice;

        Visual = new ImageVisual
        {
            Control = this,
            Width = 128,
            Height = 128
        };
    }

    public override BaseControl Create() => new ImageControl(_resourceManager, _graphicsDevice);

    protected override void MakeExposedProperties()
    {
        base.MakeExposedProperties();

        var imgVisual = (ImageVisual)Visual;

        ImageResourceIdProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<Ulid>(
            "Image resource",
            () => _imageResourceId,
            "Appearance".ToPipedPath(),
            "The image resource displayed by this control.",
            SetImageResource));

        TintColorProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<Color>(
            "Tint color",
            () => imgVisual.TintColor,
            "Appearance".ToPipedPath(),
            "Color tint multiplied with the image texture (White = original colors).",
            c => imgVisual.TintColor = c));

        PreserveAspectRatioProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<bool>(
            "Preserve aspect ratio",
            () => imgVisual.PreserveAspectRatio,
            "Appearance".ToPipedPath(),
            "If enabled, keeps the original proportions of the image inside the control bounds.",
            v => imgVisual.PreserveAspectRatio = v));
    }

    private void SetImageResource(Ulid resourceId)
    {
        if (_imageResourceId == resourceId && _loadedTexture != null)
            return;

        _imageResourceId = resourceId;

        _loadedTexture?.Dispose();
        _loadedTexture = null;

        var imgVisual = (ImageVisual)Visual;
        imgVisual.Texture = null;

        if (resourceId == Ulid.Empty)
            return;

        _resourceManager.GetResource(resourceId).OnSuccess(data =>
        {
            using var ms = new MemoryStream(data.ToArray(), writable: false);
            _loadedTexture = Texture2D.FromStream(_graphicsDevice, ms);
            imgVisual.Texture = _loadedTexture;
        });
    }
    
    public override void OnUpdate(in double elapsedTime)
    {
    }

    public override void SyncVisual()
    {
    }
}