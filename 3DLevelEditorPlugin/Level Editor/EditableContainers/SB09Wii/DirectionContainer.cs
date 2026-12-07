using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using OpenTK.Graphics;
using Plankton.Rendering;
using SB09WiiAsset;

namespace Plankton.Special_Editors.Level_Editor.EditableContainers.SB09Wii
{
    public class DirectionContainer : EditableContainer
    {
        public Direction asset => (Direction)entry.entity;

        public DirectionContainer(TOCEntry entry)
        {
            this.entry = entry;
            renderType = SelectableRenderableRenderType.NONE;

        }

        public override Vector3 GetPosition() // Used for focusing on object
        {
            return asset.location.GetVector3();
        }
        public override void SetPosition(Vector3 pos)
        {
            asset.location = new HoArchive.float3(pos);
        }

        public override Vector3 GetRotation()
        {
            return asset.direction.GetVector3();
        }

        public override void SetRotation(Vector3 rot)
        {
            asset.direction = new float3(rot);

            asset.Update(this.entry); // BECAUSE BSPs are shit
        }
        /*
        public override Vector3 GetScale()
        {
            return new Vector3(1 / asset.fov);
        }

        public override void SetScale(Vector3 scale)
        {
            asset.fov = 3.0f / (scale.X + scale.Y + scale.Z);
        }*/

        public override Matrix4x4 GetInstanceMatrix()
        {
            Matrix4x4 mat = Matrix4x4.Identity;

            Vector3 ypr = asset.direction.GetVector3();
            mat = Matrix4x4.CreateFromYawPitchRoll(ypr.X, ypr.Y, ypr.Z);
            

            return mat * Matrix4x4.CreateTranslation(GetPosition());
        }

        public override void AddRenderInstances(PrimitiveInstance baseinstance, RenderHelper helper)
        {
            //if (isHaloMask) { return; } // Custom drawing code for halo

            //Vector3 position = GetPosition();

            baseinstance.data.matrix = Matrix4x4.CreateFromYawPitchRoll((float)(-Math.PI / 2.0), 0, 0) * GetInstanceMatrix();
            baseinstance.data.color = GlobalRenderSettings.directionColor;

            helper.AddLine(baseinstance);
        }



    }
}
