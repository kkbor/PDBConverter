using PDBLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace PDBViewer.Vizualization
{
    public partial class ProteinVisualizer
    {
        private const int DepthLevels = 16;

        private const byte NearShade = 45;
        private const byte FarShade = 225;

        public Model3DGroup BuildDepthCueingModel(
            IEnumerable<Bonds> bonds,
            ProjectionCamera camera,
            int atomCount)
        {
            var group = new Model3DGroup();
            var bondList = bonds.ToList();

            if (bondList.Count == 0)
                return group;

            Vector3D direction = camera.LookDirection;

            if (direction.LengthSquared < 0.000001)
                return group;

            direction.Normalize();

            Point3D cameraPosition = camera.Position;

            double GetDepth(Atoms atom)
            {
                var position = new Point3D(
                    atom.X,
                    atom.Y,
                    atom.Z);

                return Vector3D.DotProduct(
                    position - cameraPosition,
                    direction);
            }

            // Zakres głębokości wszystkich końców wiązań.
            var atoms = bondList
                .SelectMany(b => new[] { b.Atom1, b.Atom2 })
                .Distinct()
                .ToList();

            double minDepth = atoms.Min(GetDepth);
            double maxDepth = atoms.Max(GetDepth);

            double range = Math.Max(
                maxDepth - minDepth, 0.000001);

            var meshes = new MeshGeometry3D[DepthLevels];

            for (int i = 0; i < DepthLevels; i++)
                meshes[i] = new MeshGeometry3D();

            int cylinderSides = GetCylinderSides(atomCount);

            foreach (var bond in bondList)
            {
                double depth1 = GetDepth(bond.Atom1);
                double depth2 = GetDepth(bond.Atom2);

                double depth = (depth1 + depth2) / 2.0;

                double normalized =
                    (depth - minDepth) / range;

                int level = Math.Clamp(
                    (int)(normalized * (DepthLevels - 1)),
                    0,
                    DepthLevels - 1);

                var p1 = new Point3D(
                    bond.Atom1.X,
                    bond.Atom1.Y,
                    bond.Atom1.Z);

                var p2 = new Point3D(
                    bond.Atom2.X,
                    bond.Atom2.Y,
                    bond.Atom2.Z);

                AddCylinderMesh(
                    meshes[level],
                    p1,
                    p2,
                    BondRadius,
                    cylinderSides);
            }

            for (int i = 0; i < DepthLevels; i++)
            {
                var mesh = meshes[i];

                if (mesh.Positions.Count == 0)
                    continue;

                double t = (double)i / (DepthLevels - 1);

                byte shade = (byte)(
                    NearShade +
                    (FarShade - NearShade) * t);

                var color = Color.FromRgb(
                    shade, shade, shade);

                var material = new DiffuseMaterial( new SolidColorBrush(color));


                material.Freeze();
                mesh.Freeze();

                group.Children.Add(
                    new GeometryModel3D(mesh, material)
                    {
                        BackMaterial = material
                    });
            }

            group.Freeze();

            return group;
        }
    }
}