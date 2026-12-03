"""Append explosion and fracture concept storyboards to the projectile catalogue."""
from pathlib import Path
from zipfile import ZipFile
from PIL import Image
from docx import Document
from docx.shared import Inches

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Export_Dan_Web_Va_Sang_Tao'
SOURCE = OUT / 'DANH_MUC_91_DAN_WEB_VA_SANG_TAO.docx'
TARGET = OUT / 'DANH_MUC_91_DAN_KEM_HIEU_UNG_NO_VA_VO_MANH.docx'
PANELS = [
    ('HIEU_UNG_DAN_NO_MANH.png', 'Đạn nổ mạnh', [
        ('N01', 'Đậu tụ điện • concept 01', 'Tia điện phân nhánh vàng, lõi chớp trắng xanh; vòng xung lam mở rộng rồi tan thành hồ quang.'),
        ('N02', 'Sồi dung nham • concept 08', 'Vỏ sồi bật tung, dung nham cam bắn thành tia; mảnh vỏ tối văng xa rồi tàn lửa rơi xuống.'),
        ('N03', 'Lựu hẹn giờ • concept 19', 'Lõi nổ trắng đỏ, vỏ quả tách thành mảng lớn; nước quả và hạt đỏ phóng mạnh theo nhiều hướng.'),
        ('N04', 'Thiên thạch thanh long • concept 37', 'Chạm đất tạo ngôi sao nổ tím hồng, vòng chấn động; vảy xanh và mảnh tím văng khỏi tâm.'),
        ('N05', 'Đậu nhật thực • concept 12', 'Nén tối tại tâm rồi bung vòng tím với mép vàng; hạt sáng tản nhanh và để lại dư ảnh trăng.'),
        ('N06', 'Đèn bí ma trơi • concept 29', 'Chớp lửa cam làm vỏ bí bật tung; vòng xung và khói tím theo sau, kết thúc bằng tàn lửa.'),
    ]),
    ('HIEU_UNG_DAN_VO_MANH.png', 'Đạn vỡ mạnh và mảnh văng', [
        ('V01', 'Hạt lăng kính • concept 06', 'Tinh thể hồng nứt rồi vỡ thành các mảnh lăng kính sắc lớn; mảnh nhỏ lấp lánh theo quỹ đạo.'),
        ('V02', 'Dừa giáp bật • concept 16', 'Vỏ dừa cong và đai giáp tách mạnh; cơm dừa trắng, bụi và mảnh vỏ rơi theo lực hút.'),
        ('V03', 'Sao sương vỡ • concept 18', 'Các nhánh băng gãy tỏa tròn; mảnh xanh lớn, tuyết vụn và sương lạnh tan dần.'),
        ('V04', 'Hạch khoan • concept 15', 'Vỏ hạch cùng mũi khoan vỡ thành mảnh nâu và mảnh kim loại; sóng bụi nén lan thấp.'),
        ('V05', 'Chùm muối kết tinh • concept 31', 'Cụm muối rạn dây chuyền, bung góc cạnh trắng lam; bụi bột trắng lắng sau chớp va chạm.'),
        ('V06', 'Hạt gai xuyên giáp • concept 03', 'Mũi bạc gãy thành những mảnh dài, lá bị xé thành vụn; vệt chém trắng nhấn hướng va đập.'),
    ]),
]

doc = Document(SOURCE)
original_images = len(doc.inline_shapes)
doc.add_page_break()
doc.add_heading('Bổ sung: đạn nổ và vỡ mạnh', 0)
doc.add_paragraph('12 mẫu hiệu ứng minh họa: 6 đạn nổ mạnh và 6 đạn vỡ mạnh. Mỗi hàng trên bảng là một mẫu, đọc từ trái sang phải qua 4 trạng thái. Mã concept tham chiếu phần B của danh mục 91 mục.')
doc.add_paragraph('Nhịp chuyển động đề xuất: 1 — tiếp xúc (0–0,05 giây); 2 — chớp nổ/vỡ cực đại (0,05–0,12 giây); 3 — vòng xung và mảnh văng (0,12–0,30 giây); 4 — mảnh rơi, khói và tàn hạt (0,30–0,65 giây). Đây là mốc thời gian thiết kế, chưa phải animation đã cài trong Unity.')
doc.add_paragraph('Ưu tiên chớp tâm ngắn, mảnh lớn có hướng bay rõ, mảnh nhỏ theo sau và vòng xung mở rộng nhanh để tạo cảm giác lực mạnh. Giữ ngoại hình vật liệu khác nhau: băng sắc và lạnh, vỏ hạt nặng và bụi, nước quả loang, lửa phát sáng.')

for filename, title, legends in PANELS:
    path = OUT / filename
    assert path.is_file(), path
    with Image.open(path) as im:
        width, height = im.size
        im.verify()
    doc.add_page_break()
    doc.add_heading(title, 1)
    doc.add_paragraph('Đọc theo hàng từ trên xuống; mỗi hàng có 4 trạng thái liên tiếp từ trái sang phải.')
    factor = min(6.2 / width, 8.1 / height)
    doc.add_picture(str(path), width=Inches(width * factor), height=Inches(height * factor))
    doc.add_page_break()
    doc.add_heading('Chú giải — ' + title.lower(), 1)
    table = doc.add_table(rows=1, cols=3)
    table.style = 'Light Shading Accent 1'
    for cell, label in zip(table.rows[0].cells, ['Mã', 'Đạn gốc', 'Hướng thể hiện']):
        cell.text = label
    for record in legends:
        for cell, value in zip(table.add_row().cells, record):
            cell.text = value

doc.add_paragraph('Ảnh được vẽ bằng công cụ imagegen tích hợp, theo phong cách bảng concept trước. Đây là bảng minh họa các giai đoạn để duyệt hình ảnh; chưa phải sprite sheet nền trong suốt hoặc asset animation đã kiểm thử.')
doc.add_paragraph('Ảnh PNG đi kèm: HIEU_UNG_DAN_NO_MANH.png và HIEU_UNG_DAN_VO_MANH.png. Prompt tạo hình được lưu trong thư mục impact_prompts.')
doc.save(TARGET)
with ZipFile(TARGET) as archive:
    assert archive.testzip() is None
check = Document(TARGET)
assert len(check.inline_shapes) == original_images + 2
assert len([p for p in check.paragraphs if p.style.name == 'Heading 2']) == 91
print(f'Created {TARGET}\nEmbedded images: {len(check.inline_shapes)}; new boards: 2; effect designs: 12.')
