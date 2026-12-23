using System.Collections.Generic;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

public class SpriteMesher
{
    public const double AlphaThreshold = 0.5;
    public const double Thickness = 4.0;

    private readonly List<Vector3> _vertices = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Vector2> _uvs = [];
    private Image _image;

    public static ArrayMesh MeshTexture(Texture2D texture)
    {
        Image image = GetTextureImage(texture);
        ArrayMesh mesh = new SpriteMesher().FromImage(image);
        mesh.SurfaceSetMaterial(0, CreateMaterial(ImageTexture.CreateFromImage(image)));
        return mesh;
    }

    /// <summary>3D materials ignore an AtlasTexture's region, and its get_image() fails on compressed atlases</summary>
    public static Image GetTextureImage(Texture2D texture)
    {
        if (texture is AtlasTexture)
        {
            AtlasTexture atlasTexture = (AtlasTexture)texture;
            return GetTextureImage(atlasTexture.Atlas).GetRegion((Rect2I)atlasTexture.Region);
        }
        Image image = texture.GetImage();
        if (image.IsCompressed())
        {
            image.Decompress();
        }
        return image;
    }

    public static StandardMaterial3D CreateMaterial(Texture2D texture)
    {
        StandardMaterial3D material = new();
        material.AlbedoTexture = texture;
        material.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        material.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
        material.AlphaScissorThreshold = (float)AlphaThreshold;
        return material;
    }

    /// <summary>The mesh is 1 unit wide, centred on the origin, one pixel thick, facing +Z.</summary>
    public ArrayMesh FromImage(Image image)
    {
        _vertices.Clear();
        _normals.Clear();
        _uvs.Clear();
        _image = image;
        if (_image.IsCompressed())
        {
            _image = (Image)image.Duplicate();
            _image.Decompress();
        }

        int width = _image.GetWidth();
        int height = _image.GetHeight();
        Vector2 pixel = new Vector2((float)(1.0 / width), (float)(1.0 / height));
        double z = pixel.X * Thickness / 2.0;

        // Front & Back faces are a single quad each taking advantage of transparency
        AddQuad(new Vector3(-0.5f, 0.5f, (float)z), new Vector3(0.5f, 0.5f, (float)z), new Vector3(-0.5f, -0.5f, (float)z), new Vector3(0.5f, -0.5f, (float)z),
            Vector3.Back, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1));
        AddQuad(new Vector3(0.5f, 0.5f, (float)-z), new Vector3(-0.5f, 0.5f, (float)-z), new Vector3(0.5f, -0.5f, (float)-z), new Vector3(-0.5f, -0.5f, (float)-z),
            Vector3.Forward, new Vector2(1, 0), new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1));

        // Sides are per-pixel, wherever an opaque pixel borders a transparent one
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!IsOpaque(x, y))
                    continue;
                double left = x * (double)pixel.X - 0.5;
                double right = left + pixel.X;
                double top = 0.5 - y * (double)pixel.Y;
                double bottom = top - pixel.Y;
                Vector2 uV = (new Vector2(x, y) + new Vector2(0.5f, 0.5f)) * pixel;

                if (!IsOpaque(x - 1, y))
                {
                    AddQuad(new Vector3((float)left, (float)top, (float)-z), new Vector3((float)left, (float)top, (float)z),
                        new Vector3((float)left, (float)bottom, (float)-z), new Vector3((float)left, (float)bottom, (float)z),
                        Vector3.Left, uV, uV, uV, uV);
                }
                if (!IsOpaque(x + 1, y))
                {
                    AddQuad(new Vector3((float)right, (float)top, (float)z), new Vector3((float)right, (float)top, (float)-z),
                        new Vector3((float)right, (float)bottom, (float)z), new Vector3((float)right, (float)bottom, (float)-z),
                        Vector3.Right, uV, uV, uV, uV);
                }
                if (!IsOpaque(x, y - 1))
                {
                    AddQuad(new Vector3((float)left, (float)top, (float)-z), new Vector3((float)right, (float)top, (float)-z),
                        new Vector3((float)left, (float)top, (float)z), new Vector3((float)right, (float)top, (float)z),
                        Vector3.Up, uV, uV, uV, uV);
                }
                if (!IsOpaque(x, y + 1))
                {
                    AddQuad(new Vector3((float)left, (float)bottom, (float)z), new Vector3((float)right, (float)bottom, (float)z),
                        new Vector3((float)left, (float)bottom, (float)-z), new Vector3((float)right, (float)bottom, (float)-z),
                        Vector3.Down, uV, uV, uV, uV);
                }
            }
        }

        Godot.Collections.Array arrays = [];
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _uvs.ToArray();
        ArrayMesh arrMesh = new();
        arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return arrMesh;
    }

    private bool IsOpaque(int x, int y)
    {
        if (x < 0 || y < 0 || x >= _image.GetWidth() || y >= _image.GetHeight())
            return false;
        return _image.GetPixel(x, y).A >= AlphaThreshold;
    }

    /// <summary>a, b, c, d = top-left, top-right, bottom-left, bottom-right as seen from outside</summary>
    private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 uVA, Vector2 uVB, Vector2 uVC, Vector2 uVD)
    {
        _vertices.AddRange([c, a, b, c, b, d]);
        _uvs.AddRange([uVC, uVA, uVB, uVC, uVB, uVD]);
        for (int i = 0; i < 6; i++)
        {
            _normals.Add(normal);
        }
    }
}
