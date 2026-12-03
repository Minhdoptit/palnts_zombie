"""Draw-plan and Word layout for an impact illustration inside every projectile entry."""
from pathlib import Path
import json
import sys
from docx import Document
from docx.shared import Inches, Pt
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from build_web_projectile_catalogue import VI_NAMES, hyperlink

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Export_Dan_Web_Va_Sang_Tao'
ART = OUT / 'hieu_ung_tung_loai'
ART.mkdir(exist_ok=True)

# Visual proposals, not assertions that every source game's mechanics are identical.
RAW = '''green pea, small green pulp splat and pea skin chips|Đậu bẹt tại điểm chạm, bung dịch xanh và vài mảnh vỏ nhỏ; hạt bắn tản rồi tan. Không nổ lửa.
icy cyan pea, cold blue flash ice chips frost mist|Chớp lạnh xanh, mảnh băng nhỏ văng quanh tâm; sương trắng tan sau cùng.
purple mushroom puff spore, soft violet powder cloud|Bào tử phồng nhẹ rồi tản thành bụi tím mềm, không tạo mảnh cứng hay cầu lửa.
orange fire pea, brief flame bloom and ember scatter|Đậu lửa bùng thành chớp vàng cam, lưỡi lửa tỏa ngắn; kết thúc bằng tàn lửa.
slender cactus spike, hard white contact spark and broken green tip|Gai chạm bằng tia lóe trắng nhỏ; đầu gai gãy, vài vụn xanh rơi xuống, không nổ diện rộng.
yellow five pointed star, sharp golden contact flash then star glitter|Ngôi sao lóe vàng tại điểm trúng, vỡ thành hạt sáng hình sao rồi tắt.
green cabbage, torn broad leaves and pale core pieces|Bắp cải dập lõi, các lớp lá xanh bung thành mảnh lớn và vụn lá rơi thấp.
gold corn kernel, squash and small yellow kernel fragments|Hạt ngô nứt và dẹt, bung vụn vàng nhỏ; không có vụ nổ lửa.
yellow butter pat, sticky flattened yellow smear and soft drops|Bơ ép bẹt thành mảng dính màu vàng, giọt bơ văng ngắn rồi chảy; không vỡ giòn.
striped green watermelon, big red flesh splash rind arcs black seeds|Dưa vỡ thành miếng vỏ cong, thịt đỏ và hạt đen phóng ra; vòng nước ép lan tại tâm.
icy blue watermelon, blue rind shards red flesh snow mist|Dưa băng bung vỏ xanh lam, thịt quả và tuyết vụn; màn sương lạnh mỏng tan sau mảnh lớn.
huge corn cob missile, large yellow white explosion corn kernels husk debris|Bắp ngô phát nổ bằng chớp trắng vàng lớn, lõi và hạt ngô văng mạnh qua vòng xung bụi.
huge orange boss fireball, massive orange flame impact dark smoke|Cầu lửa boss bùng lửa cam rộng, vành lửa nhọn mở nhanh; khói tối và tàn đỏ theo sau.
huge cyan boss iceball, violent blue ice shatter low cold fog|Cầu băng boss vỡ thành tảng băng xanh lớn, chớp lạnh và vòng sương trắng thấp.
orange basketball, contact squash bounce with dust no explosion|Bóng rổ ép dẹt lúc chạm rồi nảy tiếp; vệt bụi và đường đàn hồi thể hiện lực, không vẽ nổ lửa.
wooden green edged boomerang, white slash contact then return arc intact|Boomerang lướt cắt bằng vệt trắng, tiếp tục vòng quay còn nguyên; vài vụn va chạm nhỏ tan phía sau.
giant cabbage, very large green leaf burst pale core debris|Bắp cải lớn bung nhiều lớp lá và mảnh lõi to hơn bản thường; quầng bụi xanh rộng rồi lắng.
large green pea, enlarged green pulp splash and skin fragments|Đậu lớn dập mạnh thành dịch xanh và vỏ đậu dày, hạt bắn xa hơn đậu thường.
brown coconut cannonball, bright impact burst thick shell white flesh|Dừa nứt mạnh với chớp vàng trắng; mảng vỏ nâu và cơm trắng tách khỏi vòng bụi.
giant coconut, huge shock ring oversized shell slabs white flesh|Dừa khổng lồ bung mảng vỏ lớn, vòng xung rộng; mảnh nặng rơi trước, bụi và cơm dừa theo sau.
giant green pea, powerful green white flash wide pulp shock splash|Đậu khổng lồ tạo tâm chớp trắng xanh và vòng dịch đậu lớn, mảnh vỏ bật mạnh rồi rơi.
orange glowing plasma orb, white energy bloom orange rings sparks|Plasma bung quầng năng lượng trắng cam và vòng sáng; tan thành tia điện nhỏ, không có vỏ quả.
giant orange plasma orb, enormous white hot energy bloom concentric rings|Plasma lớn mở nhiều vòng xung đồng tâm quanh lõi trắng, tia cam kéo dài rồi tắt.
aquamarine bowling bulb, impact flash cyan bounce trail bulb remains intact|Củ xanh ngọc nén nhẹ tại va chạm, lóe sáng lam rồi nảy theo hướng mới; củ còn nguyên.
blue bowling bulb, blue impact streak bounce trail bulb remains intact|Củ xanh dương chạm bằng vệt lực xanh đậm và hạt sáng; chuyển hướng nảy, không nổ tung.
orange bowling bulb, strong orange contact flash bounce bulb intact|Củ cam tạo chớp va chạm vàng cam mạnh, bật nảy tiếp với vệt cong; giữ nguyên thân củ.
brown avocado pit seed, small hard shell crack pale chips dust|Hạt quả nứt vỏ cứng, vài mảnh nâu và bụi nhạt bắn ra; không nổ cháy.
banana rocket, explosive golden flash banana peel strips smoke|Tên lửa chuối bùng chớp vàng, vỏ chuối xé thành dải và vòng khói bụi lan rộng.
green homing needle, precise white sparkle snapped needle tip|Kim dẫn đường tạo tia chạm trắng sắc; mũi gãy và hạt sáng tắt nhanh, không bùng diện rộng.
flaming red pepper, hot orange flare red skin bits embers|Ớt cháy phụt lửa đỏ cam khi vỡ, vỏ ớt bật khỏi tâm; tàn lửa tản thấp.
purple white rutabaga, split vegetable flesh purple peel arcs|Củ cải tách thịt trắng và vỏ tím thành mảng, bụi thực vật và giọt nhựa bắn ngắn.
dandelion explosive seed, bright golden burst fine seeds and fluff|Hạt nổ bồ công anh bung chớp vàng với hạt và tơ trắng, sau đó thành đám bụi tơi nhẹ.
slender yellow orange stinger, narrow piercing flash insectlike tip fragments|Ngòi chích tạo tia đâm hẹp, đầu ngòi gãy và vài hạt vàng rơi; tránh vẽ như lựu đạn.
orange akee seed, bounce contact spark intact seed curved trail|Hạt A.K.E.E. chạm lóe vàng rồi nảy tiếp, giữ thân hạt; đường cong cho thấy hướng bật mới.
giant red strawberry, juicy red splash green calyx chunks seeds|Dâu tây bung dịch đỏ và mảng thịt quả, đài xanh văng theo; vòng nước ép lan khỏi tâm.
glowing purple spore shroom spore, violet contact puff small sprout silhouette|Bào tử tím mở thành mây bụi phát sáng; mầm nấm được dùng như dấu hiệu gợi hình, không phải mảnh nổ cứng.
rough primal stone pea, hard rocky crack grey stone chips brown dust|Đậu đá chạm mạnh bằng chớp ngắn, mảnh đá xám bật ra và bụi nâu lắng thấp.
small purple nightshade petal blade, violet slash dissipating petals|Cánh Nightshade cắt qua bằng vệt tím hẹp, cánh vụn và bụi tối tan nhanh.
large empowered purple nightshade petal, bright sweeping violet slash|Cánh cường hóa tạo vệt chém tím sáng và mảnh cánh lớn hơn, đuôi ánh sáng kéo dài.
pink heart projectile, rosy contact bloom heart shaped particles|Trái tim nở thành quầng hồng, cánh hoa và hạt sáng hình tim tản ra; không có khói cháy đen.
napalm fire pea, wide orange red fireball burning droplets smoke|Đậu napalm bung khối lửa đỏ cam lớn, giọt cháy tản và khói sẫm kéo theo.
small purple dusk lobber bud, small violet petal blast purple dust|Nụ Dusk thường nổ ngắn thành cánh tím và bụi tối; tâm sáng nhỏ, vành bung gọn.
medium purple dusk bud, stronger magenta petal burst wider ring|Nụ cấp 3 bung chớp hồng tím rõ hơn, cánh hoa tỏa rộng và vòng bụi tăng kích thước.
large purple dusk bud, strong magenta explosion layered petals|Nụ cấp cao mở nhiều lớp cánh tím với tâm chớp mạnh; hạt sáng và bụi bay xa hơn.
giant purple dusk bud, massive violet petal explosion bright central flash|Nụ khổng lồ bung vòng cánh lớn, lõi trắng tím và màn bụi tối; tách lớp mảnh to rồi hạt nhỏ.
cyan electric pea, thin contact lightning continuous orb passing onward|Đậu điện lướt qua với hồ quang lam phân nhánh và vệt sáng tiếp diễn; không mặc định phá hủy viên đạn tại mục tiêu đầu.
red apple core, impact squash apple flesh chunks brief daze stars|Lõi táo dập thành vụn thịt trắng và vỏ đỏ; ngôi sao va chạm nhỏ nhấn lực đập.
giant red super apple, heavy apple fragmentation wide pale pulp splash|Siêu táo vỡ mảng thịt lớn, vỏ đỏ bật mạnh qua vòng dịch nhạt; bụi và hạt rơi sau.
small dark violet shadow pea, black purple contact puff violet sparks|Đậu bóng tối tản thành chớp tím và mây tối cô đặc, điểm sáng nhỏ rời tâm rồi tắt.
unpowered plant food shadow pea, dense purple energy impact cloud ring|Đậu bóng tối Plant Food chưa cường hóa mở quầng tím đậm, vòng xung mỏng và bụi tối lan quanh.
empowered shadow spirit bomb, huge dark purple sphere violet ring implosion|Cầu bóng tối cường hóa nén lõi đen rồi bung vòng tím lớn; hạt tối bị hút vào và tia sáng tỏa ra.
yellow bullet, tiny white yellow hit spark small yellow chips|Đạn vàng chạm bằng tia lóe vàng trắng rất gọn, vài vụn nhỏ bay thẳng rồi tắt.
red bullet, small red white contact flash red fragments|Đạn đỏ tạo chớp trắng viền đỏ và vụn đỏ gọn; không tự thêm vụ nổ lớn nếu chưa có cơ chế tương ứng.
cold blue blast, expanding pale blue frost fan snow particles|Luồng lạnh trải quạt băng xanh nhạt, tuyết mịn và sương trắng; tan mềm thay vì vỡ như quả đặc.
cyan capacitor pea three electric rings, third hit chain yellow lightning|Chạm lóe xanh; ở nhịp kích hoạt, ba vòng điện co rồi phóng tia vàng sang mục tiêu gần, để lại hồ quang tan nhanh.
amber honey blob, sticky golden splash strings and lingering puddle|Mật ép thành giọt vàng kéo sợi, rơi tạo vũng hổ phách; không nổ hoặc tạo mảnh giòn.
silver armor piercing thorn seed, hard white slash intact piercing dart|Mũi gai xuyên bằng vệt trắng sắc, vụn giáp nhỏ văng ở hai bên; đạn giữ hướng bay đến giới hạn xuyên.
green crescent leaf boomerang, mint slash and intact return arc|Lá chém bằng cung xanh sáng rồi quay về còn nguyên; chỉ vụn lá nhỏ tản nhẹ, không vỡ thân đạn sớm.
purple gravity berry, inward violet implosion and orbital dust ring|Quả trọng lực co lõi tím, hút hạt bụi về tâm rồi mở vòng quỹ đạo thấp; mảnh chuyển hướng vào trong.
pink crystal seed, sharp prism fracture three forward shards|Tinh thể lóe trắng hồng, tách đúng ba mảnh chính về phía trước; vụn sáng nhỏ tan, không chia tiếp vô hạn.
blue bubble with white seed, watery pop radial droplets blue splash|Bong bóng căng rồi bục thành giọt nước xanh và hạt trắng; vòng nước mỏng tắt nhanh, không nổ lửa.
cracked magma acorn, lava explosion dark shell chunks ember puddle|Vỏ sồi bật mạnh, dung nham cam và mảnh tối phóng ra; đốm nóng cùng tàn lửa lưu ở điểm chạm.
white dandelion puff, spiral wind impact feather seeds pushed outward|Tơ trắng bị cuốn thành vòng gió, hạt bay theo đường xoắn; hiệu ứng nhấn lực đẩy thay vì mảnh nổ cứng.
green spore capsule, attached glowing pod delayed green powder burst|Nang bám trước rồi mới bung mây bào tử xanh, vỏ nang mở và bụi phát sáng tản; phân biệt rõ pha chờ và pha nổ.
gold sunflower seed, sunburst mark fine golden rays|Hạt tạo hoa sáng vàng nhỏ và dấu mặt trời tại mục tiêu; tia vàng tắt dần, không vẽ nổ gây hại diện rộng.
black violet eclipse pea gold crescent, triggered violet ring gold fragments|Khi gặp dấu sáng, lõi tối nén rồi bung vòng tím viền vàng; nếu không kích combo chỉ là chớp tím nhỏ.
red blue magnet seed, metal armor chips drawn toward magnetic pulse|Hạt bám giáp rồi phát vòng từ đỏ lam, vụn kim loại bị kéo về tâm; không dùng khói lửa.
orange corrosive citrus drop, sizzling green orange liquid armor etching|Giọt cam bẹt thành chất lỏng sủi xanh vàng trên giáp; bọt nhỏ và vệt ăn mòn thay cho mảnh nổ.
walnut drill projectile, grinding sparks shell debris repeated contact|Mũi khoan tì vào mục tiêu với tia ma sát và vụn vỏ theo nhịp; khi kết thúc mới rơi các mảnh nhỏ.
armored coconut, shell crack white flesh debris then smaller intact bounce|Dừa nứt vỏ một phần với cơm trắng và bụi bắn ra, phần lõi còn lại bật nảy cho lượt thứ hai.
fan of five cactus needles, several tiny sharp white impact stars|Các kim tạo nhiều điểm chạm trắng sắc rải hẹp, đầu kim gãy nhỏ; không gom thành một quả nổ tròn.
blue frost star, three cold marks then ice shatter frost lock ring|Mỗi chạm thêm dấu lạnh; đủ ba dấu mới bung sao băng và vòng khóa lạnh, mảnh băng sắc tan trong sương.
red pomegranate grenade, delayed huge red juice seed explosion|Quả nằm chờ rồi chớp trắng đỏ, vỏ lựu vỡ thành mảng và hạt đỏ phóng mạnh; sóng dịch lan khỏi tâm.
purple grape, purple bounce splash tiny droplets intact smaller grape|Nho bật bằng vệt dịch tím gọn và vòng lực, hạt chính tiếp tục nảy giữa các mục tiêu; không vỡ hết ngay lần đầu.
popcorn kernel, attached gold seed second hit white popcorn pop|Hạt vàng gắn trước, phát sau làm bung bắp trắng; vụn ngô và sóng bụp nhỏ tỏa ngắn.
green corkscrew bamboo dart, piercing spiral green slash bamboo chips|Mũi tre chạm bằng xoắn sáng xanh và mảnh tre mỏng; vệt dài tăng theo quãng bay để gợi lực tích lũy.
bronze sound seed blue sound rings, third resonance concentric pulse|Va chạm phát vòng âm xanh; đủ dấu cộng hưởng thì các vòng đồng tâm chồng sáng rồi giãn ra, không dùng mảnh quả.
bronze clock seed blue face, soft blue temporal ripple clock motes|Hạt mở trường nhịp chậm thành vòng xanh mềm, vệt kim đồng hồ và bụi đồng trôi chậm; không nổ cháy.
green vine seed tendril, shell opens sprouting binding root coils|Vỏ hạt hé mở tại chạm, tua xanh bật ra quấn chân; mảnh vỏ rơi nhẹ dưới vòng lá.
brown burrowing root spear, upward dirt burst root tip splinters|Rễ trồi lên tạo cột đất ngắn, mảnh đất và đầu rễ bật lên rồi rơi xuống; lực đi từ dưới lên.
ruby rose petal disc, red slicing flash torn petal scatter|Đĩa cánh hồng cắt thành vệt đỏ sáng, cánh rách tản chéo và bụi hồng tan sau đường chém.
yellow banana boomerang, yellow contact slash intact curved return|Chuối chạm bằng cung vàng và vụn vỏ rất nhỏ, vẫn giữ hình để lượn sang hàng rồi quay lại.
orange pumpkin spirit orb, purple orange pulse shell scraps spectral wisps|Đèn bí phát xung cam tím, vụn vỏ và khói ma trơi cuộn sang bên; vệt ngang gợi việc đổi hàng.
purple ink drop, opaque sticky ink splat dark droplets|Mực bẹt thành mảng tím đậm trên vùng va chạm, giọt văng ngắn và vệt chảy; không tạo cầu lửa hoặc mảnh sắc.
white salt crystal cluster, angular white shards brittle surface coating|Muối rạn thành mảnh góc cạnh trắng lam, bột trắng bám mục tiêu và bụi mịn lắng; biểu thị lớp giòn chờ đòn sau.
striped peppermint bead, alternating sharp white flash and mint cold puff|Phát lẻ vỡ bằng chớp trắng đỏ sắc; phát chẵn tan thành quầng bạc hà xanh mát, khác nhau rõ về màu và nhịp.
winged maple seed glider, angled leaf impact wing splinters|Hạt phong lượn chéo rồi va bằng vệt lá đỏ, cánh mỏng gãy và hạt nâu rơi theo quỹ đạo ngắn.
blue resin capsule, elastic blue splash stretching tether snapping later|Nhựa vỡ mềm thành giọt lam rồi kéo dây dính; dây căng sau bước đi mới đứt, tạo tia bật nhỏ thay vì nổ ngay.
firefly gold seed, yellow green light motes bright target marker|Hạt lóe vàng xanh, ba đốm sáng bay quanh dấu soi; không cần vỏ nổ lớn vì vai trò chính là đánh dấu mục tiêu.
fast brown coffee bean, compressed white gold impact coffee flakes|Cà phê va với chớp vàng trắng hẹp, vỏ nâu tách và vụn cà phê văng theo hướng bay nhanh.
purple dragonfruit meteor lime scales, magenta central blast two side chunks|Thiên thạch nổ tâm tím hồng, vảy xanh bật ra; hai mảnh chính rơi sang hai ô kề, hạt nhỏ tắt sau cùng.'''

rows = [line.split('|', 1) for line in RAW.splitlines()]
assert len(rows) == 91
web = json.loads((OUT/'nguon_anh_web.json').read_text(encoding='utf-8'))
ideas = json.loads((OUT/'y_tuong_moi.json').read_text(encoding='utf-8'))
names = [f'{VI_NAMES[i]} / {r["name"]}' for i,r in enumerate(web)] + [r[0] for r in ideas]

def prompts():
    jobs=[]
    for start in range(0,91,12):
        subset=rows[start:start+12]
        instructions=(
            'Create ONE portrait illustrated VFX reference sheet. EXACT grid of 2 columns and 6 rows, 12 equal rectangular panels, '
            'image edge-to-edge grid, no title, no header, no footer, no decorative frame, no outer margin. Thin straight dark grid lines. '
            'Warm ivory background. Each panel is a miniature three-stage left-to-right story: incoming botanical projectile on LEFT, '
            'matching contact impact or explosion in CENTER, matching fragments or continuation on RIGHT. All stages stay inside their own panel. '
            'Consistent polished cartoon 2D mobile botanical lane defense art, bold outlines, saturated colors, cel shading. '
            'Clear material differences and strong directional motion. Never force an explosion for sticky liquids, bouncing objects or piercing shots: '
            'show their stated impact and continuation. Large readable projectile and effect silhouettes. '
            'Only writing allowed is each panel ID in its top-left corner. '
            'Read panels row-major: top-left, top-right, then next row left and right. Render each panel EXACTLY as described; never duplicate another panel. '
            'For reference, numbers are global catalogue numbers, not row labels. Panel list:\n')
        instructions+='\n'.join(f'{start+j+1:02d}: {row[0]}' for j,row in enumerate(subset))
        if len(subset)<12:
            instructions+='\nLeave remaining 5 panels completely blank ivory. Do not invent more projectiles.'
        jobs.append({'index':len(jobs)+1,'prompt':instructions,'filename':f'impact_{len(jobs)+1:02d}.png','start':start+1,'count':len(subset)})
    (ART/'prompts.json').write_text(json.dumps(jobs,ensure_ascii=False,indent=2),encoding='utf-8')
    (ART/'mo_ta_91_hieu_ung.json').write_text(json.dumps([{'id':i+1,'name':names[i],'visual':r[0],'impact':r[1]} for i,r in enumerate(rows)],ensure_ascii=False,indent=2),encoding='utf-8')
    return jobs

def crop_picture(doc,path,slot):
    # Word's native picture cropping: the original raster stays intact in the DOCX.
    from PIL import Image
    with Image.open(path) as im:
        width,height=im.size
    inline=doc.add_picture(str(path),width=Inches(6),height=Inches(6*height/(3*width)))
    rect=OxmlElement('a:srcRect')
    col=slot%2; row=slot//2
    rect.set('l',str(col*50000)); rect.set('r',str((1-col)*50000))
    rect.set('t',str(round(row/6*100000))); rect.set('b',str(round((5-row)/6*100000)))
    fill=inline._inline.graphic.graphicData.pic.blipFill
    fill.insert(1,rect)

def build():
    jobs=prompts()
    for job in jobs: assert (ART/job['filename']).is_file(),job['filename']
    doc=Document()
    sec=doc.sections[0]; sec.top_margin=sec.bottom_margin=Inches(.6)
    doc.styles['Normal'].font.name='Arial'; doc.styles['Normal'].font.size=Pt(10)
    doc.styles['Normal'].paragraph_format.space_after=Pt(4)
    doc.styles['Normal'].paragraph_format.line_spacing=1.0
    doc.styles['Heading 1'].font.size=Pt(16)
    doc.styles['Heading 2'].font.size=Pt(12)
    footer=sec.footer.paragraphs[0]
    footer.add_run('Đạn và hiệu ứng riêng từng loại • Trang ')
    page=OxmlElement('w:fldSimple'); page.set(qn('w:instr'),'PAGE'); footer._p.append(page)
    doc.add_heading('91 mục đạn — hình va chạm theo từng loại',0)
    doc.add_paragraph('Mỗi loại có hình đạn, hình va chạm/nổ/vỡ riêng và mô tả tương ứng ngay trong mục của nó. 54 mục đầu là đạn/biến thể tham khảo web; 37 mục sau là ý tưởng thiết kế mới.')
    doc.add_paragraph('Hình mới là đề xuất mỹ thuật: đọc mỗi khung từ trái sang phải — đạn đang bay, lúc chạm, rồi mảnh văng hoặc đường bay tiếp. Không phải mọi loại đều nổ: bơ/mật/mực loang dính; đạn nảy và xuyên tiếp tục bay; đạn nổ mới có sóng xung và mảnh văng mạnh. Các hình không khẳng định cơ chế của mọi phiên bản PvZ.')
    doc.add_paragraph('Mỗi mục được đặt trên một trang để dễ xem và duyệt hình. Ảnh nhúng trực tiếp trong Word. Hình concept chưa phải animation hoặc sprite đã tích hợp vào Unity.')
    doc.add_paragraph('Công cụ tạo hình: imagegen tích hợp. Prompt và bảng đối chiếu từng số mục lưu tại hieu_ung_tung_loai/prompts.json và hieu_ung_tung_loai/mo_ta_91_hieu_ung.json; hiệu chỉnh bào tử ở correction_prompt.txt.')
    for i,(visual,impact) in enumerate(rows):
        doc.add_page_break()
        doc.add_heading(f'{i+1:02d}. {names[i]}',1)
        doc.add_paragraph('THAM KHẢO WEB' if i<54 else 'Ý TƯỞNG MỚI')
        if i<54:
            image=OUT/web[i]['image']
            from PIL import Image
            with Image.open(image) as im: w,h=im.size
            factor=min(1.6/w,1.0/h)
            doc.add_picture(str(image),width=Inches(w*factor),height=Inches(h*factor))
            p=doc.add_paragraph(); hyperlink(p,'Nguồn ảnh đạn gốc',web[i]['file_page'])
        else:
            idea=ideas[i-54]
            doc.add_paragraph('Hình dáng: '+idea[1])
            doc.add_paragraph('Cách hoạt động đề xuất: '+idea[2])
        doc.add_heading('Hình đạn → va chạm → kết quả',2)
        board=ART/jobs[i//12]['filename']
        if i//12==0 and (ART/'impact_01_corrected.png').is_file():
            board=ART/'impact_01_corrected.png'
        crop_picture(doc,board,i%12)
        p=doc.add_paragraph(); p.add_run('Nổ/vỡ như thế nào: ').bold=True; p.add_run(impact)
        if i>=54:
            doc.add_paragraph('Thông số thử nghiệm: '+ideas[i-54][3])
            doc.add_paragraph('Vai trò và giới hạn: '+ideas[i-54][4])
        doc.add_paragraph('Nhịp hình gợi ý: tiếp xúc ngắn → đỉnh lực rõ → mảnh/hạt tản hoặc đạn tiếp tục; thời lượng điều chỉnh theo cơ chế từng loại.')
    target=OUT/'91_LOAI_DAN_MOI_LOAI_CO_HINH_NO_VO_RIENG.docx'
    doc.save(target)
    check=Document(target)
    assert len([p for p in check.paragraphs if p.style.name=='Heading 1'])==91
    assert len(check.inline_shapes)==145
    from zipfile import ZipFile
    with ZipFile(target) as z:
        assert z.testzip() is None
        xml=z.read('word/document.xml').decode()
        assert xml.count('<a:srcRect ')==91
    print(f'Created {target}; 91 item-specific cropped illustrations + 54 original images.',flush=True)

if __name__=='__main__':
    if '--prompts' in sys.argv:
        print(json.dumps(prompts(),ensure_ascii=True))
    else: build()
