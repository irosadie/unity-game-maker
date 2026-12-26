"""python3 tools/audio/make.py [sfx|music|textures|all]  -> writes to Assets/Example/Feedback/Resources/Feedback"""
import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Example/Feedback/Resources/Feedback')
what = sys.argv[1] if len(sys.argv) > 1 else 'all'
for name, folder in (('sfx', 'Audio'), ('music', 'Music'), ('textures', 'Textures')):
    if what not in (name, 'all'): continue
    out = os.path.join(ROOT, folder); os.makedirs(out, exist_ok=True)
    t = time.time(); __import__(name).build(out); print(name, f'{time.time() - t:.1f} s')
