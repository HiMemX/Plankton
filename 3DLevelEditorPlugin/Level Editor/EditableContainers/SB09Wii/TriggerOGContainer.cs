using System;
using System.Collections.Generic;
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
    public class TriggerOGContainer : EditableContainer
    {
        public TriggerOG asset => (TriggerOG)entry.entity;

        private Vector3 scale;
        private Vector3 rotation; // Used for editing purposes, not actually part of TriggerOG



        public TriggerOGContainer(TOCEntry entry)
        {
            this.entry = entry;
            renderType = SelectableRenderableRenderType.NONE;

        }

        public override Vector3 GetPosition() // Used for focusing on object
        {
            switch (asset.subtype)
            {
                case enTriggerSubtype.BOX: 
                    return ((TriggerBox)asset.triggerSubtype).Transform.GetSystemMatrix().Translation;

                case enTriggerSubtype.SPHERE:
                    return ((TriggerSphere)asset.triggerSubtype).Center.GetVector3();
            }

            return new Vector3();
        }
        public override void SetPosition(Vector3 pos)
        {
            switch (asset.subtype)
            {
                case enTriggerSubtype.BOX:
                    ((TriggerBox)asset.triggerSubtype).Transform.SetTranslation(pos);
                    break;

                case enTriggerSubtype.SPHERE:
                    ((TriggerSphere)asset.triggerSubtype).Center = new float3(pos);
                    break;
            }

        }

        public void SetBoxRotation(Vector3 rot)
        {
            // Hacky algorithm

            Matrix4x4 inv;
            Matrix4x4.Invert(Matrix4x4.CreateFromYawPitchRoll(rotation.X, rotation.Y, rotation.Z), out inv);
            Vector3 translation = GetPosition();


            rotation = rot;

            Matrix4x3 mat43 = ((TriggerBox)asset.triggerSubtype).Transform;
            // Remove translation
            mat43.SetTranslation(Vector3.Zero);

            Matrix4x4 mat = mat43.GetSystemMatrix();

            // Remove previous rotation (inverse matrix of the old rotation value)
            // Apply new rotation
            mat = (mat * inv) * Matrix4x4.CreateFromYawPitchRoll(rot.X, rot.Y, rot.Z);
            ((TriggerBox)asset.triggerSubtype).Transform = new Matrix4x3(mat);

            // Re-add translation
            ((TriggerBox)asset.triggerSubtype).Transform.SetTranslation(translation);
        }

        public override void SetRotation(Vector3 rot)
        {
            switch (asset.subtype)
            {
                case enTriggerSubtype.BOX:
                    SetBoxRotation(rot);
                    break;
            }
        }

        public override Vector3 GetRotation()
        {
            rotation = Vector3.Zero;
            return rotation;
            
        }

        public override Vector3 GetScale()
        {
            scale = Vector3.One;
            return scale;
        }

        public void SetBoxScale(Vector3 scale)
        {
            Matrix4x4 inv;
            Matrix4x4.Invert(Matrix4x4.CreateScale(this.scale.X, this.scale.Y, this.scale.Z), out inv);
            Vector3 translation = GetPosition();


            Matrix4x3 mat43 = ((TriggerBox)asset.triggerSubtype).Transform;
            mat43.SetTranslation(Vector3.Zero);

            Matrix4x4 mat = mat43.GetSystemMatrix();


            mat = (mat * inv) * Matrix4x4.CreateScale(scale.X, scale.Y, scale.Z);
            ((TriggerBox)asset.triggerSubtype).Transform = new Matrix4x3(mat);
            ((TriggerBox)asset.triggerSubtype).Transform.SetTranslation(translation);
        }


        public override void SetScale(Vector3 scale)
        {
            switch (asset.subtype)
            {
                case enTriggerSubtype.BOX:
                    SetBoxScale(scale);
                    break;

                case enTriggerSubtype.SPHERE:
                    ((TriggerSphere)asset.triggerSubtype).Radius *= (scale.X + scale.Y + scale.Z) / (this.scale.X + this.scale.Y + this.scale.Z);
                    break;
            }

            this.scale = scale;
        }

        public override Matrix4x4 GetInstanceMatrix()
        {
            switch (asset.subtype)
            {
                case enTriggerSubtype.BOX:
                    return ((TriggerBox)asset.triggerSubtype).Transform.GetSystemMatrix();

                case enTriggerSubtype.SPHERE:
                    TriggerSphere sphere = ((TriggerSphere)asset.triggerSubtype);
                    return Matrix4x4.CreateScale(sphere.Radius) * Matrix4x4.CreateTranslation(sphere.Center.GetVector3());
            }

            return Matrix4x4.Identity;

        }

        private void RenderSphere(PrimitiveInstance baseinstance, RenderHelper helper)
        {
            baseinstance.data.matrix = GetInstanceMatrix();
            baseinstance.data.color = GlobalRenderSettings.triggerSphereColor;

            baseinstance.data.drawMaskSelected = enumDrawStageMask.DRAW_HIGHLIGHT | enumDrawStageMask.DRAW_REGULAR;
            baseinstance.data.drawMaskUnselected = enumDrawStageMask.DRAW_NONE;

            helper.AddSphere(baseinstance);
            

            baseinstance = baseinstance.Clone();
            baseinstance.data.drawMaskSelected = enumDrawStageMask.DRAW_NONE;
            baseinstance.data.drawMaskUnselected = enumDrawStageMask.DRAW_REGULAR | enumDrawStageMask.DRAW_SELECTION;
            baseinstance.data.color = OpenTK.Mathematics.Color4.Black;
            
            helper.AddWireframeSphere(baseinstance);
        }

        private void RenderBox(PrimitiveInstance baseinstance, RenderHelper helper)
        {
            baseinstance.data.matrix = ((TriggerBox)asset.triggerSubtype).Transform.GetSystemMatrix();
            baseinstance.data.color = GlobalRenderSettings.triggerBoxColor;
            baseinstance.data.drawMaskSelected = enumDrawStageMask.DRAW_REGULAR;
            baseinstance.data.drawMaskUnselected = enumDrawStageMask.DRAW_NONE;


            helper.AddCube(baseinstance);
            //Debug.debugWindow.AddEntry("RenderBox", baseinstance.drawMaskSelected.ToString());

            baseinstance = baseinstance.Clone();
            baseinstance.data.drawMaskSelected = enumDrawStageMask.DRAW_ALL;
            baseinstance.data.drawMaskUnselected = enumDrawStageMask.DRAW_REGULAR | enumDrawStageMask.DRAW_SELECTION;

            baseinstance.data.color = OpenTK.Mathematics.Color4.Black;
            Matrix4x4 mat = GetInstanceMatrix();
            


            helper.AddWireframeCube(baseinstance);

            return;

            // Bottom face
            PrimitiveInstance line1 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f)) * mat);
            helper.AddLine(line1);

            PrimitiveInstance line2 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, 0.5f)) * mat);
            helper.AddLine(line2);

            PrimitiveInstance line3 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, 0.5f)) * mat);
            helper.AddLine(line3);

            PrimitiveInstance line4 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, -0.5f)) * mat);
            helper.AddLine(line4);

            // Top face
            PrimitiveInstance line5 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f)) * mat);
            helper.AddLine(line5);

            PrimitiveInstance line6 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, 0.5f)) * mat);
            helper.AddLine(line6);

            PrimitiveInstance line7 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)) * mat);
            helper.AddLine(line7);

            PrimitiveInstance line8 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, -0.5f)) * mat);
            helper.AddLine(line8);

            // Vertical edges
            PrimitiveInstance line9 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f)) * mat);
            helper.AddLine(line9);

            PrimitiveInstance line10 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f)) * mat);
            helper.AddLine(line10);

            PrimitiveInstance line11 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f)) * mat);
            helper.AddLine(line11);

            PrimitiveInstance line12 = baseinstance.Clone(helper.GetLineMatrix(new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)) * mat);
            helper.AddLine(line12);
        }

        public override void AddRenderInstances(PrimitiveInstance baseinstance, RenderHelper helper) {
            //RenderHelper.SetupShader(GetInstanceMatrix(), new OpenTK.Graphics.Color4(0f, 0f, 1f, 0.1f));
            //SimpleShapeRender();

            switch (asset.subtype)
            {
                case enTriggerSubtype.BOX:
                    RenderBox(baseinstance, helper);
                    break;

                case enTriggerSubtype.SPHERE:
                    RenderSphere(baseinstance, helper);
                    break;
            }

            
            
                
        }

        private void SimpleShapeRender()
        {
            //if (asset.subtype == enTriggerSubtype.BOX) { RenderHelper.RenderSimpleCube(); }
        }
    }
}
