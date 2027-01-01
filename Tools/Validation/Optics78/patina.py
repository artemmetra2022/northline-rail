"""Bake the linear repeatable four-channel data map. No external images.
R,G: signed orange-peel slopes, B: deposition/runoff, A: atmospheric density.
Rebuild: python Tools/Validation/Optics78/patina.py from the project root.
"""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates
from PIL import Image

def bake(size=512):
    rng = np.random.default_rng(78041)
    def noise(sigma):
        v = gaussian_filter(rng.normal(size=(size,size)), sigma, mode="wrap")
        return (v-v.mean())/v.std()
    def warp(layer, scale):
        xy = np.indices((size,size)) + scale*np.stack([noise(21),noise(27)])
        return map_coordinates(layer,xy,order=1,mode="grid-wrap")
    # Stochastic orange peel under a few wider, shallow press marks.
    height = .68*noise(.92) + .57*noise(3) + .73*noise((14,6)) + .64*noise(11)
    slope = [(np.roll(height,-1,k)-np.roll(height,1,k))*.19 for k in (1,0)]
    oxide = .108*noise((34,4)) + .086*noise(17) + .07*noise((8,1.3)) + .044*noise(.63)
    # Large lobes are advected, not just independent noise octaves.
    cloud = warp(.85*noise(33) + .39*noise(14),14)
    cloud += .35*warp(noise(6),3) + .19*noise(2.6) + .095*noise(.93)
    channels = [*slope, oxide, .166*(cloud-cloud.mean())/cloud.std()]
    return np.rint(255*np.clip(.5+np.stack(channels,-1),0,1)).astype('u1')[::-1]

if __name__ == '__main__':
    Image.fromarray(bake()).save(Path("Assets/Rail/Resources/Patina78.png"))
