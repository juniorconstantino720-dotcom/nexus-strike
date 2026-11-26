#!/usr/bin/env python3
"""Structural checks for Nexus Strike soldier GLB and USDZ exports."""
import json
import os
import struct
import sys
import zipfile

EXPECTED = {"Idle", "Walk", "Run", "Aim", "Fire", "Reload"}

def fail(message):
    raise SystemExit("ASSET VALIDATION FAILED: " + message)

def validate_glb(path):
    if not os.path.isfile(path) or os.path.getsize(path) < 20:
        fail("GLB is missing or too small")
    with open(path, "rb") as stream:
        header = stream.read(12)
        if len(header) != 12:
            fail("truncated GLB header")
        magic, version, total_length = struct.unpack("<4sII", header)
        if magic != b"glTF" or version != 2:
            fail("invalid GLB magic or version")
        if total_length != os.path.getsize(path):
            fail("GLB header length does not match file size")
        chunk_header = stream.read(8)
        if len(chunk_header) != 8:
            fail("missing GLB JSON chunk")
        chunk_length, chunk_type = struct.unpack("<I4s", chunk_header)
        if chunk_type != b"JSON":
            fail("first GLB chunk is not JSON")
        try:
            doc = json.loads(stream.read(chunk_length).decode("utf-8").rstrip(" "))
        except Exception as exc:
            fail("invalid GLB JSON chunk: " + str(exc))

    animations = {item.get("name", ""): item for item in doc.get("animations", [])}
    missing = sorted(EXPECTED - set(animations))
    if missing:
        fail("GLB missing animation clips: " + ", ".join(missing))
    for name in sorted(EXPECTED):
        clip = animations[name]
        if not clip.get("channels") or not clip.get("samplers"):
            fail("animation clip has no channels or samplers: " + name)
        for channel in clip["channels"]:
            sampler_index = channel.get("sampler")
            if not isinstance(sampler_index, int) or sampler_index < 0 or sampler_index >= len(clip["samplers"]):
                fail("animation channel references an invalid sampler: " + name)
            target = channel.get("target", {})
            if not isinstance(target.get("node"), int) or target["node"] < 0 or not target.get("path"):
                fail("animation channel has an invalid target: " + name)

    skins = doc.get("skins", [])
    if not skins:
        fail("GLB has no skin/skeleton")
    nodes = doc.get("nodes", [])
    joint_nodes = set()
    for skin in skins:
        joints = skin.get("joints", [])
        if not joints:
            fail("GLB contains an empty skin")
        if any(not isinstance(index, int) or index < 0 or index >= len(nodes) for index in joints):
            fail("skin references an invalid joint node")
        joint_nodes.update(joints)

    for name in sorted(EXPECTED):
        clip = animations[name]
        animated_joints = {
            channel.get("target", {}).get("node")
            for channel in clip.get("channels", [])
            if channel.get("target", {}).get("node") in joint_nodes
        }
        if not animated_joints:
            fail("animation does not animate any skeleton joint: " + name)
    if not doc.get("meshes"):
        fail("GLB has no mesh")
    if not doc.get("materials"):
        fail("GLB has no materials")
    weighted = sum(
        1 for mesh in doc["meshes"]
        for primitive in mesh.get("primitives", [])
        if "JOINTS_0" in primitive.get("attributes", {})
        and "WEIGHTS_0" in primitive.get("attributes", {})
    )
    if weighted == 0:
        fail("GLB has no JOINTS_0 / WEIGHTS_0 skinned primitive")
    print("GLB VALIDATION PASSED")
    print("Animation clips:", ", ".join(sorted(animations)))
    print("Skins:", len(skins), "| Meshes:", len(doc["meshes"]),
          "| Materials:", len(doc["materials"]), "| Skinned primitives:", weighted)
    print("GLB bytes:", os.path.getsize(path))

def validate_usdz(path):
    if not os.path.isfile(path) or os.path.getsize(path) < 20:
        fail("USDZ is missing or too small")
    try:
        with zipfile.ZipFile(path) as archive:
            infos = archive.infolist()
            bad = archive.testzip()
            if bad:
                fail("corrupt USDZ member: " + bad)
            if not infos:
                fail("USDZ archive is empty")
            names = [info.filename for info in infos]
            usd_layers = [name for name in names if name.lower().endswith((".usd", ".usda", ".usdc"))]
            if not usd_layers:
                fail("USDZ contains no USD layer")
            if names[0] not in usd_layers:
                fail("USDZ root layer is not the first archive entry")
            compressed = [info.filename for info in infos if info.compress_type != zipfile.ZIP_STORED]
            if compressed:
                fail("USDZ entries must be uncompressed: " + ", ".join(compressed))
            print("USDZ PACKAGE VALIDATION PASSED")
            print("Root USD layer:", names[0])
            print("USD layers:", ", ".join(usd_layers))
            print("USDZ entries:", len(names), "| bytes:", os.path.getsize(path))
            payload = b"".join(archive.read(name) for name in usd_layers)
            tokens = [token for token in (b"SkelRoot", b"Skeleton", b"SkelAnimation", b"SkelBindingAPI") if token in payload]
            print("Visible skeletal schema tokens:", ", ".join(token.decode() for token in tokens) or "not readable in binary layer")
    except zipfile.BadZipFile:
        fail("USDZ is not a valid ZIP-based USDZ archive")

if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        fail("usage: validate_enemy_soldier_glb.py model.glb [model.usdz]")
    validate_glb(sys.argv[1])
    if len(sys.argv) == 3:
        validate_usdz(sys.argv[2])
