# 한울대학교 맵 조립 코드 실행기
# 사용: python -X utf8 ub.py [--dry] [--timeout 초] [--dir 폴더] [--proj 프로젝트경로] Class.Method ['json 인자']
#   예: bash mkall.sh  →  python -X utf8 ub.py --timeout 1500 --dir w_all Uni.MapAll '["",""]'
# uni/*.cs 에 --dir 폴더의 *.cs(같은 이름이면 그쪽이 이김)를 더해 한 파일로 묶고, 그 프로젝트를 연 Unity 편집기에서 실행한다.
# 필요한 것: unity CLI(unity command …)와 프로젝트의 com.unity.pipeline 패키지, 그리고 프로젝트를 연 Unity 편집기.
# 프로젝트는 기본으로 이 폴더의 두 단계 위(저장소 맨 위)다.
import sys, re, subprocess, os, glob, time
S = os.path.dirname(os.path.abspath(__file__)); D = os.path.join(S, 'uni')
a = sys.argv[1:]; dry = '--dry' in a; a = [x for x in a if x != '--dry']; to = 600; src = None; tag = str(os.getpid())
if '--timeout' in a: i = a.index('--timeout'); to = int(a[i + 1]); del a[i:i + 2]
if '--dir' in a: i = a.index('--dir'); src = a[i + 1]; del a[i:i + 2]
if not os.path.isabs(src or '.') and src: src = os.path.join(S, src)
if '--proj' in a: i = a.index('--proj'); P = os.path.abspath(a[i + 1]); del a[i:i + 2]
else: P = os.path.normpath(os.path.join(S, '..', '..'))
files = {os.path.basename(f): f for f in glob.glob(os.path.join(D, '*.cs'))}
if src: files.update({os.path.basename(f): f for f in glob.glob(os.path.join(src, '*.cs'))})
us = set(); body = []
for n in sorted(files):
    t = open(files[n], encoding='utf-8-sig').read(); out = []
    for l in t.split('\n'):
        m = re.match(r'^\s*using\s+(static\s+)?[\w.]+(\s*=\s*[\w.<>]+)?\s*;\s*$', l)   # using 은 맨 위로 모은다 (그래서 이름 겹침은 별칭으로 피한다)
        if m: us.add(l.strip()); out.append('')
        else: out.append(l.rstrip('\r'))
    body.append((n, out))
od = os.path.join(P, 'Temp', 'UniversityBuilder'); os.makedirs(od, exist_ok=True)
o = os.path.join(od, 'bundle_%s.cs' % tag); lines = sorted(us); where = []
for n, out in body: where.append((len(lines) + 1, n)); lines += out
open(o, 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
def fix(s):                                      # 묶음 줄 번호 → 원래 파일:줄
    def q(m):
        ln = int(m.group(2)); f = [(a0, n) for a0, n in where if a0 <= ln]
        return '%s%s:%d' % (m.group(1), f[-1][1], ln - f[-1][0] + 1) if f else m.group(0)
    return re.sub(r'((?:line |bundle_\d+\.cs:(?:line )?|bundle_\d+\.cs\())(\d+)', q, s)
cmd = ['unity', 'command', 'script', 'run', '--project-path', P, '--file', o, '--timeout', str(to)]
if dry: cmd += ['--dry-run', 'true']
if a: cmd += ['--entry', a[0] if a[0].startswith('HanulBuild.') else 'HanulBuild.' + a[0]]
if len(a) > 1: cmd += ['--args', a[1]]
try:                                             # 한 번에 한 작업만 편집기를 쓴다 (Windows)
    import msvcrt
    lock = open(os.path.join(od, 'editor.lock'), 'a+'); t0 = time.time()
    while True:
        try: lock.seek(0); msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1); break
        except OSError:
            if time.time() - t0 > 3000: print('편집기가 50분 넘게 사용 중'); sys.exit(9)
            time.sleep(1.5)
except ImportError: lock = None; t0 = time.time()
w = time.time() - t0; t1 = time.time()
try: r = subprocess.run(cmd, capture_output=True, text=True, encoding='utf-8', errors='replace', shell=True)
finally:
    if lock: lock.seek(0); msvcrt.locking(lock.fileno(), msvcrt.LK_UNLCK, 1)
    os.remove(o)
t = fix((r.stdout + r.stderr).strip()); print(t[:9000]); print('[exit %d, %.1fs, waited %.1fs]' % (r.returncode, time.time() - t1, w)); sys.exit(r.returncode)
