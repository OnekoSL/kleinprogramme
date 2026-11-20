from pathlib import Path
import json
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'runtime/python-deps'))
from lupa.lua53 import LuaRuntime
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'tools'))
from build import ROOT, assemble
from reference import generate
generate()

code = assemble().read_text(encoding='ascii')
runtime = LuaRuntime(encoding='latin-1')
# Text metrics mimic the small font's conservative width; native rendering is checked separately.
runtime.execute('''
function print(s,x,y,c,f,scale,small) return #tostring(s)*4 end
function pmem(i,v) return 0 end
function cls(...) end function rect(...) end function rectb(...) end
function line(...) end function circ(...) end function circb(...) end
function clip(...) end
function poke(...) end
''')
runtime.execute(code)
runtime.execute((ROOT/'tests/spec.lua').read_text(encoding='ascii'))
count = runtime.eval('TEST.run()')
runtime.execute((ROOT/'artifacts/reference.lua').read_text(encoding='ascii'))
runtime.execute((ROOT/'tests/economy.lua').read_text(encoding='ascii'))
count += runtime.eval('ECONTEST.run()')
runtime.execute((ROOT/'tests/expansion.lua').read_text(encoding='ascii'))
count += runtime.eval('EXPTEST.run()')
report = {'result':'passed','checks':count,'lua':runtime.eval('_VERSION'),
          'save_bytes':432,'total_slots_bytes':1024,'code_bytes':len(code.encode('ascii'))}
(ROOT/'artifacts/unit-tests.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
