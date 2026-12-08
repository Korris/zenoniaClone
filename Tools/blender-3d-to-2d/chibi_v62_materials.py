"""Toon (cel) materials for the 3D-to-2D trial: 3 flat shade steps + outline shell.

Diffuse -> Shader to RGB -> constant ColorRamp -> x base colour -> Emission, so the render
holds exact flat colours (EEVEE only). Outline = inverted hull material with backface culling,
dark brown #49372E like the RO Soft Adventure sprite rule.
"""
import bpy

_cache = {}
OUTLINE_RGB = (0x49 / 255, 0x37 / 255, 0x2E / 255)


def _srgb_to_linear(c):
    return tuple(((v + 0.055) / 1.055) ** 2.4 if v > 0.04045 else v / 12.92 for v in c)


def toon(key, rgb):
    if key in _cache:
        return _cache[key]
    m = bpy.data.materials.new("toon_" + key)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2rgb = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    mix = nt.nodes.new("ShaderNodeMix")
    emis = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    # 3 shade levels + highlight band (rule: 3 shading steps + 1 highlight)
    r = ramp.color_ramp
    r.interpolation = "CONSTANT"
    r.elements[0].position, r.elements[0].color = 0.0, (0.52, 0.48, 0.50, 1)
    r.elements[1].position, r.elements[1].color = 0.18, (0.76, 0.73, 0.73, 1)
    e = r.elements.new(0.42)
    e.color = (1.0, 1.0, 1.0, 1)
    e = r.elements.new(0.88)
    e.color = (1.12, 1.12, 1.12, 1)
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    mix.inputs[7].default_value = (*_srgb_to_linear(rgb), 1)  # B input (RGBA)
    l = nt.links
    l.new(diff.outputs["BSDF"], s2rgb.inputs["Shader"])
    l.new(s2rgb.outputs["Color"], ramp.inputs["Fac"])
    l.new(ramp.outputs["Color"], mix.inputs[6])  # A input (RGBA)
    l.new(mix.outputs[2], emis.inputs["Color"])
    l.new(emis.outputs["Emission"], out.inputs["Surface"])
    _cache[key] = m
    return m


def outline_material():
    if "outline" in _cache:
        return _cache["outline"]
    m = bpy.data.materials.new("outline")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    emis = nt.nodes.new("ShaderNodeEmission")
    emis.inputs["Color"].default_value = (*_srgb_to_linear(OUTLINE_RGB), 1)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(emis.outputs["Emission"], out.inputs["Surface"])
    m.use_backface_culling = True
    _cache["outline"] = m
    return m
