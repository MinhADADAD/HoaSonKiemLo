#!/usr/bin/env python3
"""Tạo file .meta cho mọi thứ trong Assets/Resources/ArtPixel để Unity nhập đúng ngay lần đầu:
điểm ảnh sắc cạnh (Point), không nén, không mipmap, không ép kích thước về lũy thừa 2.
Dùng:  python3 Tools/pixel/make_metas.py <Assets/Resources/ArtPixel>
GUID lấy từ md5 của đường dẫn nên chạy lại không đổi."""
import os, sys, hashlib
ROOT = os.path.abspath(sys.argv[1])
def guid(rel): return hashlib.md5(("hoason-artpixel/" + rel.replace(os.sep, "/")).encode()).hexdigest()
FOLDER = "fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
TEXT = "fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
PLAT = """  - serializedVersion: 3
    buildTarget: {t}
    maxTextureSize: 4096
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
"""
TEX = """fileFormatVersion: 2
guid: {g}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 4096
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
""" + PLAT.format(t="DefaultTexturePlatform") + PLAT.format(t="Standalone") + """  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
n = 0
open(ROOT + ".meta", "w", newline="\n").write(FOLDER.format(g=guid("ArtPixel")))
for d, dirs, files in os.walk(ROOT):
    for x in dirs:
        rel = os.path.relpath(os.path.join(d, x), ROOT)
        open(os.path.join(d, x) + ".meta", "w", newline="\n").write(FOLDER.format(g=guid(rel))); n += 1
    for f in files:
        if f.endswith(".meta"): continue
        rel = os.path.relpath(os.path.join(d, f), ROOT)
        tpl = TEX if f.lower().endswith(".png") else TEXT
        open(os.path.join(d, f) + ".meta", "w", newline="\n").write(tpl.format(g=guid(rel))); n += 1
print("meta:", n + 1)
