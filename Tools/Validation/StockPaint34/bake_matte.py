#!/usr/bin/env python3
"""Re-bake the shipped coach's linear metallic/smoothness atlas.
Usage: python bake_matte.py ORIGINAL_ROLLINGSTOCK_DIR OUTPUT_ROUGH0_PNG
The original may be the 0.3.2/0.3.3 archive; no new images or random seed.
"""
import argparse, hashlib
from pathlib import Path
import numpy as np
from PIL import Image

SOURCE_SHA='4c7ac41444985f90c5ab8cc12edb0c610ed44c430c71cc94e7426d17fff27397'

def bake(folder):
    old=np.array(Image.open(folder/'rough0.png').convert('RGBA'))
    assert old.shape==(1024,1024,4) and np.all(old[:,:,:3]==0)
    assert hashlib.sha256(old[:,:,3].tobytes()).hexdigest()==SOURCE_SHA, 'Use the unmodified 0.3.2/0.3.3 mask, not a second matte bake'
    nm=np.asarray(Image.open(folder/'nrm0.png').convert('RGB'),dtype=np.float64)[:,:,:2]
    assert nm.shape==(2048,2048,2)
    # Sub-texel normal-slope variance within one smoothness texel.
    # This lightly broadens BRDF lobes in locally uneven source areas without
    # adding normal noise, a new normal map, or introducing any screen-space effect.
    samples=nm.reshape(1024,2,1024,2,2)/127.5-1
    variance=np.var(samples,axis=(1,3)).sum(axis=2)
    micro=np.minimum(np.sqrt(variance)/.09,1.)
    # URP A = perceptual smoothness; alpha is NOT linear roughness.
    # Keep source spatial structure (monotonic remap), but prevent a narrow
    # metallic-looking specular lobe even on previously near-perfect texels.
    # Perceptual roughness 0.70..0.975; GGX alpha = perceptual roughness squared.
    s=.025+.275*(old[:,:,3]/255.)**.80-.035*micro
    out=np.zeros_like(old)
    out[:,:,3]=np.rint(np.clip(s,.025,.30)*255).astype(np.uint8)
    return out

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('source',type=Path);p.add_argument('output',type=Path);a=p.parse_args()
    out=bake(a.source)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    Image.fromarray(out,'RGBA').save(a.output,optimize=True)
    print(hashlib.sha256(out[:,:,3].tobytes()).hexdigest())
