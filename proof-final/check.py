"""check.py <log>: compares what the app reported after each edit with what a developer expects to see"""
import re, sys
log = open(sys.argv[1], encoding='utf-8', errors='replace').read()
# The app's own lines separate the edits: on Windows run.sh's marker lines can get lost, because several programs write to the log
after, start = {}, log.find('@@ START')
for edit in range(1, 23):
    done = re.compile(rf'@@ DONE {edit}\b').search(log, max(start, 0))
    after[edit] = log[start:done.end()] if start >= 0 and done else ''
    start = done.end() if done else start
failed = 0
def expect(edit, *texts):
    global failed
    lines = [line for line in after.get(edit, '').splitlines() if '@@' in line and 'DONE' not in line]
    missing = [text for text in texts if not any(re.search(text, line) for line in lines)]
    failed += bool(missing)
    print(f'edit {edit}: ' + ('OK' if not missing else 'MISSING ' + ' | '.join(missing)))
shown = r'readonlyFieldsOnScreen=True '
expect(1, shown + r'\[root version 2 news\] \[helper version 1\] \[card version 1\] \[cell version 1\] \[filled for root version 2 news\]')
expect(2, shown + r'\[root version 2 news\] \[helper version 2\] .*\[filled for root version 2 news\]')
expect(3, shown + r'\[root version 2 news\] \[helper version 2\] \[card version 2\] \[cell version 2\]')
expect(4, r'TRACE .*FormatException')
expect(5, shown + r'\[root version 3 news\] \[helper version 2\] \[card version 2\] \[cell version 2\] \[filled for root version 3 news\]')
expect(6, r'EARLY PAGE APPEARS readonlyFieldOnScreen=True \[early version 2\]', r'LATER PAGE APPEARS readonlyFieldOnScreen=True \[later version 2\]')
expect(7, r'LIST AFTER EDIT 7 cells created=\d+ \[\d+ x cell version 3\]$', r'LIST SCROLLED AFTER EDIT 7 cells created=\d+ \[\d+ x cell version 3\]$')
expect(8, r'PAGES AFTER EDIT 8 <cover version 2 appeared=2 disappeared=1 filled> below: .*\[root version 3 news\] .*\[filled for root version 3 news\]')
expect(9, r'PAGES AFTER EDIT 9 <selected tab version 3 appeared=2 disappeared=1 filled> <other tab version 3 appeared=0 disappeared=0 empty>')
expect(10, r'PAGES AFTER EDIT 10 <only appearing version 4 appeared=2 disappeared=0 filled> <only disappearing version 4 appeared=1 disappeared=1 filled>')
expect(11, r'NEW PAGE AFTER EDIT 11 NewPage \[new version 1\]')
expect(12, r'NEW PAGE AFTER EDIT 12 NewPage \[new version 2\]')
expect(13, r'NEW PAGE AFTER EDIT 13 NewPage \[new version 2\] .*loads=0')
expect(14, r'NEW PAGE AFTER EDIT 14 NewPage \[new version 2\] \[helper version 3\] loads=0')
expect(15, r'NEW PAGE AFTER EDIT 15 NewPage \[new version 3\] \[helper version 3\] loads=0')
# The new views write their values back when they appear, also when the page opens. A null or another value would come from the old views
same_writes = r'(?:(?:Size=M|Amount=40|IsGift=True|Note=note),?)*'
expect(16, rf'PAGE AFTER EDIT 16 <order version 2 M 40 True note \[sent\] details=1 writes=\[{same_writes}\]>')
expect(17, r'PAGE AFTER EDIT 17 <handler version 2 \[changed\] handlers=1>')
expect(18, r'PAGE AFTER EDIT 18 <splash version 2 logo=1 filled=True opened=1>')
expect(19, rf'PAGE AFTER EDIT 19 <order version 3 M 40 True note \[status version 2\] details=1 writes=\[{same_writes}\]>')
expect(20, r'PAGE AFTER EDIT 20 <table version 1 rows=3 names=first@1,second@2 columns=2 details@1 height=80>', r'TRACE .*FormatException')
expect(21, r'PAGE AFTER EDIT 21 <table version 2 rows=3 names=first@1,second@2 columns=2 details@1 height=80>')
expect(22, r'PAGE AFTER EDIT 22 <table version 2 rows=3 names=first@1,second@2 columns=2 details@2 height=80>')
bad = re.findall(r'.*(?:WATCH EXITED|@@ CRASH|TIMEOUT|An unexpected error|restart is needed|\bENC\d{4}\b|TypeLoadException).*', log)
print('\n'.join('PROBLEM ' + line[:200] for line in bad[:10]))
print('PASS' if not failed and not bad else f'FAIL: {failed} edits, {len(bad)} problem lines')
sys.exit(bool(failed or bad))
