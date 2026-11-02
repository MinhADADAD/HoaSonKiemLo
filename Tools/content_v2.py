import json,sys
p=sys.argv[1];c=json.load(open(p,encoding='utf-8'))
meta={ # id: rarity, sect, price
 'sword':('starter','',50),'light':('common','',50),'heavy':('rare','trieu',90),'plum':('rare','mai',90),'quiet':('rare','tung',90),
 'tassel':('starter','',50),'maitassel':('rare','mai',90),'jade':('common','',50),'mirror':('common','',50),'book':('rare','',90),
 'pouch':('common','',50),'belt':('common','',50),'guard':('common','',50)}
for it in c['items']:
    r,s,pr=meta[it['id']];it.update(rarity=r,sect=s,price=pr,icon='',tint='')
c['items'][[i['id'] for i in c['items']].index('pouch')]['description']='Sức chứa thuốc +2. Dược phẩm đầu tiên mỗi trận vẫn tốn Nhịp, đồng thời nhận 4 Đỡ Đòn.'
c['items'][[i['id'] for i in c['items']].index('jade')]['description']='Điều Tức đầu trận +1 Nội Lực. Cường hóa vật nằm ngay bên phải (vd. bên trái Dược Nang: Thanh Tâm Hoàn giảm thêm 1 Khí Nghịch).'
new=[
 ('trieu','Triều Dương Kiếm',1,3,'sword','legendary','trieu',160,5,'+5 sức mạnh. Khi đang giữ Kiếm Tâm, chiêu định danh +20% hiệu quả.','item_heavy','FFD27A'),
 ('tung','Tùng Văn Trọng Kiếm',1,3,'sword','rare','tung',90,4,'+4 sức mạnh. Phản Kiếm gây thêm 5 sát thương.','item_quiet','9FD18B'),
 ('hongtassel','Hồng Lăng Kiếm Tuệ',1,1,'tassel','common','',50,0,'Nối chuôi kiếm: chiêu định danh đầu tiên mỗi trận hoàn lại 1 Nội Lực.','item_tassel','FF8A80'),
 ('bloodtassel','Huyết Ngọc Kiếm Tuệ',1,1,'tassel','rare','',90,0,'Nối chuôi kiếm: làm địch Thất Thế hồi 3 Sinh lực (tối đa 2 lần mỗi trận).','item_maitassel','D04848'),
 ('bracer','Hộ Uyển Da Thú',1,2,'armor','common','',50,0,'Đầu trận +4 Đỡ Đòn.','item_guard','C8A070'),
 ('pine','Tùng Phong Giáp',2,2,'armor','rare','tung',90,0,'Hết chu kỳ: giữ lại một nửa Đỡ Đòn thay vì mất hết.','item_mirror','8FC27A'),
 ('sachet','Giải Độc Hương Nang',1,1,'armor','common','',50,0,'Mỗi lần trúng độc nhận ít hơn 1 Độc.','item_pouch','B79AE0'),
 ('silk','Kim Ti Nội Giáp',2,2,'armor','rare','',90,0,'Lần đầu Sinh lực xuống dưới 30% mỗi trận: +10 Đỡ Đòn.','item_mirror','F0D080'),
 ('maibook','Mai Hoa Bí Phổ',2,1,'book','rare','mai',90,0,'Chiêu nở Hoa Ấn (Lạc Mai, Vạn Mai) +3 sát thương mỗi Hoa Ấn tiêu hao.','item_book','F5A0B8'),
 ('counterbook','Phản Kiếm Tâm Pháp',2,1,'book','rare','tung',90,0,'Đỡ trọn một đòn tấn công trực diện: phản 4 sát thương.','item_book','9FD18B'),
 ('qibook','Nghịch Khí Quyết',2,1,'book','legendary','trieu',160,0,'Lần Nội Thương đầu tiên mỗi trận bị hóa giải, đổi thành +2 Kiếm Ý.','item_book','FFD27A'),
 ('chainbook','Liên Hoàn Kiếm Quyết',2,1,'book','rare','',90,0,'Chiêu từ 3 lá: +1 Đỡ Đòn và +1 Phá Thế mỗi lá.','item_book','8FB8F0'),
 ('bichjade','Bích Ngọc',1,1,'jade','common','',50,0,'Cường hóa vật nằm ngay bên phải.','item_jade','8FE0B0'),
 ('songjade','Song Ngư Bội',1,2,'jade','legendary','',160,0,'Cường hóa cả hai vật nằm ngay bên phải (mỗi ô một vật).','item_jade','FFD27A'),
 ('amulet','Ngọc Phù Hộ Mệnh',1,1,'relic','legendary','',160,0,'Lần đầu gục ngã trong trận: hồi lại 15 Sinh lực rồi vỡ.','item_jade','FF8A80'),
 ('bloodpill','Huyết Khế Kiếm Hoàn',2,2,'relic','cursed','',0,3,'+3 sức mạnh mọi chiêu. Mỗi chu kỳ mất 1 Sinh lực.','item_pouch','B03030'),
 ('eye','Ma Nhãn Thạch',2,1,'relic','cursed','',0,0,'Đầu trận +2 Kiếm Ý. Mỗi trận bắt đầu mất 3 Sinh lực.','item_jade','9060C0'),
]
for (i,n,w,h,t,r,s,pr,pw,d,ic,tn) in new:
    c['items'].append(dict(id=i,name=n,width=w,height=h,tag=t,rarity=r,sect=s,price=pr,power=pw,description=d,icon=ic,tint=tn))
for e in c['enemies']: e.setdefault('art','');e.setdefault('tint','')
E=lambda **k:c['enemies'].append(dict(dodge=0,block=0,elite=True,boss=False,**k))
E(id='elite1',name='Hắc Y Đội Trưởng',hp=58,posture=24,art='bandit',tint='FF9A8A',intents=[dict(name='Tam liên trảm',kind='attack',beats=3,damage=12,amount=0),dict(name='Thét lệnh',kind='guard',beats=2,damage=0,amount=8),dict(name='Áp sát hạ thủ',kind='attack',beats=2,damage=8,amount=0)])
E(id='elite3',name='Huyết Sát Tả Sứ',hp=74,posture=28,art='blood',tint='FF8A8A',intents=[dict(name='Huyết ảnh đao',kind='bleed',beats=3,damage=12,amount=2),dict(name='Ẩn huyết bộ',kind='evade',beats=2,damage=0,amount=1),dict(name='Nghịch huyết chưởng',kind='overload',beats=2,damage=13,amount=1)])
E(id='elite4',name='Cơ Quan Thiết Nhân',hp=86,posture=36,art='puppet',tint='A8C8FF',intents=[dict(name='Thiết giáp khóa',kind='guard',beats=2,damage=0,amount=12),dict(name='Thiết quyền',kind='attack',beats=3,damage=16,amount=0),dict(name='Chấn động',kind='area',beats=3,damage=12,amount=0)])
ch=c['chapters']
spec=[ (8,['bandit','guard','assassin'],['bandit+assassin','guard+bandit','poison','guard+assassin'],'elite1'),
 (10,['poison','assassin','bandit'],['poison+assassin','poison+bandit','assassin+assassin','poison+guard'],'elite'),
 (10,['blood','guard','poison'],['blood+guard','blood+poison','blood+assassin','guard+poison'],'elite3'),
 (10,['puppet','guard','assassin'],['puppet+assassin','puppet+guard','guard+assassin','puppet+blood'],'elite4'),
 (6,['blood+poison','puppet+assassin'],['blood+puppet','poison+puppet','blood+guard'],'elite|elite3|elite4')]
for x,(f,ea,ha,el) in zip(ch,spec): x.update(floors=f,easy=ea,hard=ha,elite=el); x.pop('enemies',None)
json.dump(c,open(p,'w',encoding='utf-8'),ensure_ascii=False,indent=1)
print(len(c['items']),len(c['enemies']))
