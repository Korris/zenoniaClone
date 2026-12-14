p='D:/zenoniaClone/docs/pending-tasks.md'
s=open(p,encoding='utf-8').read()
a='ChatGPT P0 "cụm đá gần trong suốt" ở điểm xuất phát (mờ vật che? không thuộc file của agent này).\n'
assert a in s
s=s.replace(a, a.rstrip('\n')+' VÒNG 3 (build 16:02, ảnh `v2/ingame-depth-pass3/`): ChatGPT DUYỆT "APPROVED" tổng 9,2 (chiều sâu 9,4, gắn kết 9,2, bóng 9,0, nét 9,1, cây 9,3, thế giới 9,2), dừa 9,3, vỏ sò 9,1, chân vách 9,5 = chuẩn môi trường (`v2/depth-plants/sunshore-depth-ingame-review-round3-chatgpt.txt`); khoá FINAL: nền 80 px, Ground Cover V1.1, Edge V1.1, Sand Scatter V2.1, hạt cát, bóng #684B58 / trần 0,60 / phải-lên 8°. Tinh chỉnh cuối đã làm trong repo (CHƯA build): ghế L/H 0,68, dù 0,62, hero / quái 0,55. CÒN: build + xem nhanh nhiều quái đứng gần nhau; profile FPS (50-56 ở 900p/1080p; ChatGPT: nếu tốn thì cache mask bóng tĩnh theo vùng, không quay lại 0,9 texel/đơn vị); đá nhạt điểm xuất phát (32,50) = đá vẽ trong nền, P2 cho agent nền (viền +20-25 %, cát che 25-35 % đáy).\n')
open(p,'w',encoding='utf-8').write(s)
print('ok')
