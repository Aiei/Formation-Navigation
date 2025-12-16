# VAT Shader with Texture Support

This shader extends the Vertex Animation Texture (VAT) system to support regular albedo textures for object coloring.

## Features

- Full VAT animation support (position and normal textures)
- Albedo/Base texture support for colored textures
- Frame blending for smooth animation
- URP (Universal Render Pipeline) compatible
- Shadow casting support
- Basic lighting (diffuse + ambient)

## How to Use

### Method 1: Create a New Material

1. In Unity, right-click in the Project window
2. Select `Create > Material`
3. Name it (e.g., "VAT_MyCharacter_Textured")
4. In the Inspector, change the Shader to `VAT/VAT_WithTexture`
5. Assign your textures:
   - **Albedo Texture**: Your character's color/diffuse texture
   - **Position Texture**: Your VAT position texture (from VAT Baker)
   - **Normal Texture**: Your VAT normal texture (from VAT Baker)
6. Set the animation parameters (these should match your baked animation):
   - Vertex Count
   - Texture Width
   - Texture Height
   - Total Frames
   - Frame Rate
   - Rows Per Frame
   - Use Frame Blend (1 = smooth blending, 0 = no blending)

### Method 2: Convert Existing Material

If you already have a working VAT material:

1. Copy the values from your existing VAT material:
   - _VertexCount
   - _TextureWidth
   - _TextureHeight
   - _TotalFrames
   - _FrameRate
   - _RowsPerFrame
   - _UseBlend
   - _PositionTex
   - _NormalTex

2. Create a new material with the VAT_WithTexture shader
3. Paste these values into the new material
4. Add your albedo texture to the "Albedo Texture" slot

## Parameters

### Base Texture
- **Albedo Texture**: The color/diffuse map for your object
- **Base Color**: Tint color (multiplied with the albedo texture)

### VAT Properties
- **Position Texture**: Baked vertex positions
- **Normal Texture**: Baked vertex normals

### Animation Settings
- **Vertex Count**: Total number of vertices in the mesh
- **Texture Width**: Width of the VAT textures (usually 1024)
- **Texture Height**: Height of the VAT textures
- **Total Frames**: Number of animation frames baked
- **Frame Rate**: Animation playback speed (frames per second)
- **Rows Per Frame**: Number of texture rows per animation frame
- **Use Frame Blend**: Enable/disable smooth frame interpolation (0 or 1)

### Rendering
- **Smoothness**: Surface smoothness (0 = rough, 1 = smooth)
- **Metallic**: Metallic property (0 = non-metallic, 1 = metallic)

## Notes

- Make sure your albedo texture UVs match the original mesh UVs
- The shader automatically handles animation playback using `_Time`
- Supports Unity's main directional light and shadows
- Compatible with URP forward rendering

## Troubleshooting

**Animation not playing:**
- Check that _FrameRate is not 0
- Verify _TotalFrames matches your baked animation

**Texture appears wrong:**
- Ensure your UVs are set up correctly on the original mesh
- Check that the albedo texture is assigned to the correct slot

**No color showing:**
- Verify the albedo texture is assigned
- Check that Base Color is not black (0,0,0)
