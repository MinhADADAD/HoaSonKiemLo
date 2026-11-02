import json,sys
p=sys.argv[1];c=json.load(open(p,encoding='utf-8'))
R='<color=#A8322A>';B='<color=#2F4E7A>';G='<color=#8A5A10>';E='</color>'
# id: name, group, stance, dmg, block, qi, bp, dodge, keyword, text, textUp, imprint, rarity
cards=[
('hoanh','Hoành Trảm','Kiếm','Áp',4,0,0,2,0,'Diện rộng',f'Chém ngang: gây {R}4{E} sát thương lên MỌI địch.',f'Chém ngang: gây {R}6{E} sát thương lên MỌI địch.','25% sát thương chiêu lan sang các địch khác','starter'),
('truc','Trực Thứ','Kiếm','Áp',5,0,0,3,0,'Xuyên giáp',f'Đâm thẳng: gây {R}5{E} sát thương, bỏ qua toàn bộ Đỡ Đòn.',f'Đâm thẳng: gây {R}7{E} sát thương, bỏ qua toàn bộ Đỡ Đòn.','Chiêu xuyên thêm 30% Đỡ Đòn','starter'),
('diem','Điểm Kiếm','Kiếm','Áp',2,0,0,4,0,'Phong huyệt',f'Gây {R}2{E}, {G}4{E} Phá Thế. Ý Đồ hiện tại của mục tiêu giảm 4 sát thương.',f'Gây {R}2{E}, {G}4{E} Phá Thế. Ý Đồ hiện tại của mục tiêu giảm 6 sát thương.','Ý Đồ mục tiêu giảm 2 sát thương','starter'),
('thuong','Thượng Khiêu','Kiếm','Áp',3,0,0,3,0,'Hất văng',f'Xóa toàn bộ Đỡ Đòn và Né của mục tiêu, rồi gây {R}3{E}.',f'Xóa toàn bộ Đỡ Đòn và Né của mục tiêu, rồi gây {R}5{E}.','Xóa Né của mục tiêu trước khi chiêu trúng','starter'),
('ha','Hạ Trảm','Kiếm','Áp',5,0,0,3,0,'Đòn kết',f'Gây {R}5{E}; gấp đôi nếu mục tiêu Thất Thế hoặc dưới 30% máu.',f'Gây {R}7{E}; gấp đôi nếu mục tiêu Thất Thế hoặc dưới 30% máu.','Chiêu +30% sát thương lên mục tiêu Thất Thế','common'),
('hoi','Hồi Kiếm','Kiếm','Hồi',3,3,0,0,0,'Quay về',f'Gây {R}3{E}, nhận {B}3{E} Đỡ. Trở lại tay (1 lần mỗi chu kỳ).',f'Gây {R}4{E}, nhận {B}4{E} Đỡ. Trở lại tay (1 lần mỗi chu kỳ).','Hồi Kiếm trở lại tay sau chiêu (1 lần mỗi chu kỳ)','starter'),
('lientram','Liên Hoàn Trảm','Kiếm','Áp',2,0,0,1,0,'Nhiều nhát',f'3 nhát, mỗi nhát {R}2{E}; nhát trúng địch có Hoa Ấn +1.',f'4 nhát, mỗi nhát {R}2{E}; nhát trúng địch có Hoa Ấn +1.','Chiêu thêm 1 nhát và +20% sát thương','rare'),
('maidiem','Mai Hoa Điểm','Kiếm','Áp',0,0,0,2,0,'Nở hoa','Gieo 1 Hoa Ấn. Mục tiêu đã có 3 Hoa Ấn: nở — mỗi ấn gây 4 rồi mất.','Gieo 2 Hoa Ấn. Mục tiêu đã có 3 Hoa Ấn: nở — mỗi ấn gây 4 rồi mất.','Chiêu gieo thêm 1 Hoa Ấn','rare'),
('tan','Tấn Bộ','Bộ','Áp',0,2,0,2,0,'Áp sát',f'Nhận {B}2{E} Đỡ. Đòn tấn công kế tiếp +4 sát thương.',f'Nhận {B}2{E} Đỡ. Đòn tấn công kế tiếp +6 sát thương.','Chiêu +3 sát thương','starter'),
('thoai','Thoái Bộ','Bộ','Hồi',0,3,0,0,0,'Lùi tránh','Nhận Đỡ bằng 1/2 sát thương Ý Đồ gần nhất (tối thiểu 3).','Nhận Đỡ bằng 2/3 sát thương Ý Đồ gần nhất (tối thiểu 3).','Chiêu +3 Đỡ Đòn','starter'),
('bo','Hoành Bộ','Bộ','Tàng',0,3,0,0,0,'Vòng sườn',f'Nhận {B}3{E} Đỡ. Đòn kế tiếp lên mục tiêu +50% Phá Thế.',f'Nhận {B}3{E} Đỡ. Đòn kế tiếp lên mục tiêu +75% Phá Thế.','Chiêu +3 Phá Thế','starter'),
('phi','Phi Bộ','Bộ','Hồi',0,0,0,0,1,'Khinh công','Né đòn trực diện kế tiếp. Rút 1 lá.','Né đòn trực diện kế tiếp. Rút 2 lá.','Chiêu nhận Né','common'),
('tru','Trụ Bộ','Bộ','Hồi',0,5,0,0,0,'Giữ thế',f'Nhận {B}5{E} Đỡ. Đỡ Đòn không hết hạn ở cuối chu kỳ này.',f'Nhận {B}7{E} Đỡ. Đỡ Đòn không hết hạn ở cuối chu kỳ này.','Đỡ Đòn chiêu tạo ra được giữ qua chu kỳ','common'),
('thietban','Thiết Bản Kiều','Bộ','Hồi',0,3,0,0,0,'Ngả người','Ý Đồ gần nhất còn 1 Nhịp: né luôn đòn đó, kể cả diện rộng. Nếu không: 3 Đỡ.','Ý Đồ gần nhất còn 1 Nhịp: né luôn đòn đó, kể cả diện rộng. Nếu không: 4 Đỡ.','Chiêu 1 Nhịp nhận Né','rare'),
('gat','Gạt Kiếm','Thủ','Hồi',0,5,0,2,0,'Chờ đòn',f'Nhận {B}5{E} Đỡ. Đỡ trọn đòn trực diện kế tiếp: phản 5, +1 Kiếm Ý.',f'Nhận {B}7{E} Đỡ. Đỡ trọn đòn trực diện kế tiếp: phản 7, +1 Kiếm Ý.','Đỡ trọn đòn kế tiếp: +1 Kiếm Ý','starter'),
('ta','Tá Lực','Thủ','Hồi',0,3,0,0,0,'Mượn lực',f'Nhận {B}3{E} Đỡ. Phá Thế bằng 60% sát thương Ý Đồ của mục tiêu.',f'Nhận {B}3{E} Đỡ. Phá Thế bằng 80% sát thương Ý Đồ của mục tiêu.','Chiêu +Phá Thế bằng 25% sát thương Ý Đồ mục tiêu','common'),
('pha','Phá Thế','Thủ','Áp',0,0,0,12,0,'Phá chiêu',f'{G}12{E} Phá Thế. Làm mục tiêu Thất Thế: Ý Đồ hiện tại bị hủy.',f'{G}15{E} Phá Thế. Làm mục tiêu Thất Thế: Ý Đồ hiện tại bị hủy.','Chiêu làm Thất Thế: sơ hở kéo dài thêm 1 đòn','common'),
('tulang','Tứ Lạng Bạt Thiên Cân','Thủ','Hồi',0,0,0,0,0,'Chuyển lực','Ý Đồ kế tiếp của mục tiêu: một nửa sát thương dội về chính nó.','Ý Đồ kế tiếp của mục tiêu: 60% sát thương dội về chính nó.','Chiêu +4 Đỡ Đòn','rare'),
('dieu','Điều Tức','Khí','Tàng',0,0,2,0,0,'Hơi thở đều','+2 Nội Lực, -1 Khí Nghịch. Khí Nghịch đang 0: hồi 2 Sinh lực.','+2 Nội Lực, -1 Khí Nghịch. Khí Nghịch đang 0: hồi 3 Sinh lực.','Chiêu -1 Khí Nghịch','starter'),
('tu','Tụ Khí','Khí','Tàng',0,0,1,0,0,'Tích trễ','+1 Nội Lực, +1 Khí Nghịch. Khi một địch hành động kế tiếp: +3 Nội Lực.','+1 Nội Lực, +1 Khí Nghịch. Khi một địch hành động kế tiếp: +4 Nội Lực.','Chiêu tốn ít hơn 1 Nội Lực','common'),
('tinh','Tĩnh Tâm','Khí','Tàng',0,2,0,0,0,'Tâm lặng',f'Nhận {B}2{E} Đỡ. Xóa 2 Độc hoặc Xuất Huyết, +1 Kiếm Ý.',f'Nhận {B}2{E} Đỡ. Xóa 3 Độc hoặc Xuất Huyết, +1 Kiếm Ý.','+1 Kiếm Ý','common'),
('kiemkhi','Kiếm Khí','Khí','Áp',6,0,0,0,0,'Không thể né',f'Tốn 1 Nội Lực: gây {R}6{E}, không thể bị Né, xuyên 50% Đỡ.',f'Tốn 1 Nội Lực: gây {R}9{E}, không thể bị Né, xuyên 50% Đỡ.','Chiêu không thể bị Né','rare'),
('tamnhan','Tâm Nhãn','Khí','Tàng',0,0,0,0,0,'Nhìn thấu','0 Nhịp, 1 lần mỗi trận: mục tiêu lộ sơ hở (như Thất Thế). Rút 1 lá.','0 Nhịp, 1 lần mỗi trận: mục tiêu lộ sơ hở (như Thất Thế). Rút 2 lá.','Rút 1 lá','rare'),
]
out=[]
for (i,n,g,st,dm,bl,qi,bp,dg,kw,t,tu,im,rar) in cards:
    out.append(dict(id=i,name=n,group=g,stance=st,damage=dm,block=bl,qi=qi,breakPower=bp,dodge=dg,keyword=kw,text=t,textUp=tu,imprint=im,rarity=rar,description=t))
c['cards']=out
M={m['id']:m for m in c['moves']}
def alt(mid,idx,extra):
    s=M[mid]['slots'][idx].split('|')
    if extra not in s:s.append(extra)
    M[mid]['slots'][idx]='|'.join(s)
alt('mai',0,'lientram');alt('lac',1,'lientram');alt('vu',3,'maidiem');alt('vanmai',3,'maidiem')
alt('van',1,'thietban');alt('tung',0,'tulang');alt('trieu',2,'kiemkhi');alt('hai',2,'tamnhan')
json.dump(c,open(p,'w',encoding='utf-8'),ensure_ascii=False,indent=1)
print(len(out))
