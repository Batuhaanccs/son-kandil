using System.IO;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>
    /// Imports carved level geometry (.skm: chunks of positions, normals, vertex colours, indices).
    /// Colour channels: R = ambient occlusion, G = masonry blend, B = ember / wet mask.
    /// The compact binary keeps large levels out of YAML; every chunk becomes one mesh.
    /// </summary>
    [ScriptedImporter(1, "skm")]
    public sealed class CarvedMeshImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            using var reader = new BinaryReader(File.OpenRead(ctx.assetPath));
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "SKM1")
            {
                ctx.LogImportError("Not a carved mesh file.");
                return;
            }
            var root = new GameObject(Path.GetFileNameWithoutExtension(ctx.assetPath));
            ctx.AddObjectToAsset("root", root);
            ctx.SetMainObject(root);
            int chunks = reader.ReadInt32();
            for (int c = 0; c < chunks; c++)
            {
                string name = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadInt32()));
                int vertexCount = reader.ReadInt32(), indexCount = reader.ReadInt32();
                var positions = new Vector3[vertexCount];
                var normals = new Vector3[vertexCount];
                var colors = new Color32[vertexCount];
                var indices = new int[indexCount];
                for (int i = 0; i < vertexCount; i++) positions[i] = ReadVector(reader);
                for (int i = 0; i < vertexCount; i++) normals[i] = ReadVector(reader);
                for (int i = 0; i < vertexCount; i++)
                    colors[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                for (int i = 0; i < indexCount; i++) indices[i] = reader.ReadInt32();

                var mesh = new Mesh { name = name, indexFormat = vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(positions);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                ctx.AddObjectToAsset(name, mesh);

                var part = new GameObject(name);
                part.transform.SetParent(root.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>();
            }
        }

        private static Vector3 ReadVector(BinaryReader r) => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }
}
