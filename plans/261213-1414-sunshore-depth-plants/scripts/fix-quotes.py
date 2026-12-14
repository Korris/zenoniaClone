import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()
bad = chr(92) + "'" + chr(92) + "'" + chr(92) + "'"
print(s.count(bad))
s = s.replace(bad, "'''")
open(p, 'w', encoding='utf-8').write(s)
