import argparse
import os
import shutil
import struct
import copy
from PIL import Image
import UnityPy

parser = argparse.ArgumentParser(description="Injeta o herói customizado Radagast em JiME_Data.")
parser.add_argument("--game-path", default=r"d:\SteamLibrary\steamapps\common\Journeys in Middle-earth", help="Caminho da pasta do jogo")
parser.add_argument("--assets-dir", default="", help="Pasta Radagast_Assets")
parser.add_argument("--no-restore-backup", action="store_true", help="Não restaurar .steam_20260826 (usado pelo install.ps1)")
args = parser.parse_args()

# Configurações de caminhos
jime_path = args.game_path
jime_data_path = os.path.join(jime_path, "JiME_Data")
assets_dir = args.assets_dir if args.assets_dir else os.path.join(jime_path, "Radagast_Assets")

# Caminhos específicos dos arquivos
file_shared0 = os.path.join(jime_data_path, "sharedassets0.assets")
file_resources = os.path.join(jime_data_path, "resources.assets")
file_ggm = os.path.join(jime_data_path, "globalgamemanagers")

# Imagens de textura preparadas
img_portrait_path = os.path.join(assets_dir, "radagast_portrait_cropped.png")
img_icon_path = os.path.join(assets_dir, "radagast_icon_cropped.png")

print("=== INICIANDO PROCESSO DE INJEÇÃO LIMPA ===")

if not args.no_restore_backup:
    # 1. Restaurar os arquivos limpos da Steam (.steam_20260826) antes de injetar
    print("\n1. Preparando arquivos base (.steam_20260826)...")
    for fpath in (file_shared0, file_resources, file_ggm):
        bak_path = fpath + ".steam_20260826"
        if not os.path.exists(bak_path):
            shutil.copy2(fpath, bak_path)
            print(f"  Backup criado: {os.path.basename(bak_path)}")
        else:
            shutil.copy2(bak_path, fpath)
            print(f"  Restaurado de: {os.path.basename(bak_path)}")

# Helpers de escrita binária
class BinaryWriter:
    def __init__(self):
        self.data = bytearray()
    def write_int(self, val):
        self.data.extend(struct.pack("<i", val))
    def write_bool(self, val):
        self.data.extend(struct.pack("<?", val))
    def align(self, size=4):
        offset = len(self.data)
        if offset % size != 0:
            padding = size - (offset % size)
            self.data.extend(b'\x00' * padding)
    def write_long(self, val):
        self.data.extend(struct.pack("<q", val))
    def write_string(self, val):
        val_bytes = val.encode('utf-8')
        self.write_int(len(val_bytes))
        self.data.extend(val_bytes)
        self.align(4)
    def write_pptr(self, file_id, path_id):
        self.write_int(file_id)
        self.write_long(path_id)
    def write_pptr_list(self, lst):
        self.write_int(len(lst))
        for file_id, path_id in lst:
            self.write_pptr(file_id, path_id)

# Mapeamentos de dados
skills_mapping = [
    {"path_id": 999101, "id": 991, "name": "991_Rhosgobel_Rabbits", "key": "SKILL_RHOSGOBEL_RABBITS"},
    {"path_id": 999102, "id": 992, "name": "992_Animal_Aid", "key": "SKILL_ANIMAL_AID"},
    {"path_id": 999103, "id": 993, "name": "993_Cure_of_Rhosgobel", "key": "SKILL_CURE_OF_RHOSGOBEL"},
    {"path_id": 999104, "id": 994, "name": "994_Power_of_the_Istari", "key": "SKILL_POWER_OF_THE_ISTARI"},
    {"path_id": 999105, "id": 995, "name": "995_Battle_of_Wits", "key": "SKILL_BATTLE_OF_WITS"},
]

items_mapping = [
    {"path_id": 999106, "id": 9901, "name": "9901_Radagast_Rod_1", "key": "ITEM_RADAGAST_ROD_1", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Staff.png", "type": 0, "is2h": False, "lvl": 1, "upg": [(0, 999107)], "cost": 25},
    {"path_id": 999107, "id": 9902, "name": "9902_Radagast_Rod_2", "key": "ITEM_RADAGAST_ROD_2", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Staff.png", "type": 0, "is2h": False, "lvl": 2, "upg": [(0, 999108), (0, 999109)], "cost": 55},
    {"path_id": 999108, "id": 9903, "name": "9903_Radagast_Rod_3_V1", "key": "ITEM_RADAGAST_ROD_3_V1", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Staff.png", "type": 0, "is2h": False, "lvl": 3, "upg": [(0, 999110)], "cost": 85},
    {"path_id": 999109, "id": 9904, "name": "9904_Radagast_Rod_3_V2", "key": "ITEM_RADAGAST_ROD_3_V2", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Staff.png", "type": 0, "is2h": False, "lvl": 3, "upg": [(0, 999110)], "cost": 85},
    {"path_id": 999110, "id": 9905, "name": "9905_Radagast_Rod_4", "key": "ITEM_RADAGAST_ROD_4", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Staff.png", "type": 0, "is2h": False, "lvl": 4, "upg": [], "cost": 0},
    
    {"path_id": 999111, "id": 9906, "name": "9906_Radagast_Robes_1", "key": "ITEM_RADAGAST_ROBES_1", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Cloak.png", "type": 1, "is2h": False, "lvl": 1, "upg": [(0, 999112)], "cost": 25},
    {"path_id": 999112, "id": 9907, "name": "9907_Radagast_Robes_2", "key": "ITEM_RADAGAST_ROBES_2", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Cloak.png", "type": 1, "is2h": False, "lvl": 2, "upg": [(0, 999113), (0, 999114)], "cost": 55},
    {"path_id": 999113, "id": 9908, "name": "9908_Radagast_Robes_3_V1", "key": "ITEM_RADAGAST_ROBES_3_V1", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Cloak.png", "type": 1, "is2h": False, "lvl": 3, "upg": [(0, 999115)], "cost": 85},
    {"path_id": 999114, "id": 9909, "name": "9909_Radagast_Robes_3_V2", "key": "ITEM_RADAGAST_ROBES_3_V2", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Cloak.png", "type": 1, "is2h": False, "lvl": 3, "upg": [(0, 999115)], "cost": 85},
    {"path_id": 999115, "id": 9910, "name": "9910_Radagast_Robes_4", "key": "ITEM_RADAGAST_ROBES_4", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Cloak.png", "type": 1, "is2h": False, "lvl": 4, "upg": [], "cost": 0},
    
    {"path_id": 999116, "id": 9911, "name": "9911_Radagast_Pouch_1", "key": "ITEM_RADAGAST_POUCH_1", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Brooch.png", "type": 2, "is2h": False, "lvl": 1, "upg": [(0, 999117)], "cost": 25},
    {"path_id": 999117, "id": 9912, "name": "9912_Radagast_Pouch_2", "key": "ITEM_RADAGAST_POUCH_2", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Brooch.png", "type": 2, "is2h": False, "lvl": 2, "upg": [(0, 999118), (0, 999119)], "cost": 55},
    {"path_id": 999118, "id": 9913, "name": "9913_Radagast_Pouch_3_V1", "key": "ITEM_RADAGAST_POUCH_3_V1", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Brooch.png", "type": 2, "is2h": False, "lvl": 3, "upg": [(0, 999120)], "cost": 85},
    {"path_id": 999119, "id": 9914, "name": "9914_Radagast_Pouch_3_V2", "key": "ITEM_RADAGAST_POUCH_3_V2", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Brooch.png", "type": 2, "is2h": False, "lvl": 3, "upg": [(0, 999120)], "cost": 85},
    {"path_id": 999120, "id": 9915, "name": "9915_Radagast_Pouch_4", "key": "ITEM_RADAGAST_POUCH_4", "icon": "Assets/Resources/Textures_Runtime/Items/Item_Brooch.png", "type": 2, "is2h": False, "lvl": 4, "upg": [], "cost": 0},
    
    {"path_id": 999121, "id": 9916, "name": "9916_Radagast_Herbs", "key": "ITEM_RADAGAST_HERBS", "icon": "Assets/Resources/Textures_Runtime/Items/Item_FangPendant.png", "type": 2, "is2h": False, "lvl": 1, "upg": [], "cost": 0},
]

# 2. Modificar sharedassets0.assets
print("\n2. Modificando sharedassets0.assets...")
env_shared0 = UnityPy.load(file_shared0)
shared0_file = list(env_shared0.files.values())[0]

# Templates usando PathID diretamente de shared0_file.objects
template_skill_obj = shared0_file.objects[2350] # Wanderer (Skill)
template_item_obj = shared0_file.objects[2116]  # Dueling Sword (Item)
template_hero_obj = shared0_file.objects[2107]  # Aragorn (Hero)

skill_script_pptr = struct.unpack_from("<iq", template_skill_obj.get_raw_data(), 16)
item_script_pptr = struct.unpack_from("<iq", template_item_obj.get_raw_data(), 16)
hero_script_pptr = struct.unpack_from("<iq", template_hero_obj.get_raw_data(), 16)

# Criar as 5 Skills
for skill in skills_mapping:
    pid = skill["path_id"]
    new_skill = copy.copy(template_skill_obj)
    new_skill.path_id = pid
    
    writer = BinaryWriter()
    writer.write_pptr(0, 0)
    writer.write_int(1)
    writer.write_pptr(*skill_script_pptr)
    writer.write_string(skill["name"])
    writer.write_int(skill["id"])
    writer.write_string(skill["key"])
    writer.write_int(1)
    writer.write_pptr(0, 0)
    writer.write_pptr(0, 0)
    writer.write_int(0)
    
    new_skill.set_raw_data(bytes(writer.data))
    shared0_file.objects[pid] = new_skill
print("  5 Skills injetadas!")

# Criar os 16 Items
for item in items_mapping:
    pid = item["path_id"]
    new_item = copy.copy(template_item_obj)
    new_item.path_id = pid
    
    writer = BinaryWriter()
    writer.write_pptr(0, 0)
    writer.write_int(1)
    writer.write_pptr(*item_script_pptr)
    writer.write_string(item["name"])
    writer.write_int(item["id"])
    writer.write_string(item["key"])
    writer.write_string(item["icon"])
    writer.write_int(item["type"])
    writer.write_bool(item["is2h"])
    writer.align(4)
    writer.write_int(item["lvl"])
    writer.write_pptr_list(item["upg"])
    writer.write_int(item["cost"])
    
    new_item.set_raw_data(bytes(writer.data))
    shared0_file.objects[pid] = new_item
print("  16 Equipamentos injetados!")

# Criar HeroModel de Radagast
radagast_hero_pathid = 999100
new_hero = copy.copy(template_hero_obj)
new_hero.path_id = radagast_hero_pathid

writer = BinaryWriter()
writer.write_pptr(0, 0)
writer.write_int(1)
writer.write_pptr(*hero_script_pptr)
writer.write_string("18_Radagast")
writer.write_int(100)
writer.write_string("HERO_RADAGAST_NAME")
writer.write_string("RACE_ISTAR")
writer.write_string("Assets/Resources/Textures_Runtime/Heroes/Icon/Radagast_Icon.png")
writer.write_string("Assets/Resources/Textures_Runtime/Heroes/Portrait/Radagast_Portrait.png")
writer.write_pptr(0, 999111) # Robes 1
writer.write_pptr(0, 999106) # Rod 1
writer.write_pptr(0, 0)

writer.write_int(5)
for skill in skills_mapping:
    writer.write_pptr(0, skill["path_id"])
    writer.write_int(1)
    
writer.write_int(0)
writer.write_int(1)

new_hero.set_raw_data(bytes(writer.data))
shared0_file.objects[radagast_hero_pathid] = new_hero
print("  HeroModel de Radagast injetado!")

# Atualizar ProductModel do Core Set (PathID 2319)
core_set_obj = shared0_file.objects[2319]
raw_core = core_set_obj.get_raw_data()

class CoreSetReader:
    def __init__(self, data):
        self.data = data
        self.offset = 0
    def read_int(self):
        val = struct.unpack_from("<i", self.data, self.offset)[0]
        self.offset += 4
        return val
    def read_bool(self):
        val = struct.unpack_from("<?", self.data, self.offset)[0]
        self.offset += 1
        return val
    def align(self, size=4):
        if self.offset % size != 0:
            self.offset += size - (self.offset % size)
    def read_string(self):
        length = self.read_int()
        val = self.data[self.offset:self.offset+length].decode('utf-8', errors='ignore')
        self.offset += length
        self.align(4)
        return val
    def read_pptr(self):
        file_id = self.read_int()
        path_id = struct.unpack_from("<q", self.data, self.offset)[0]
        self.offset += 8
        return (file_id, path_id)
    def read_pptr_list(self):
        length = self.read_int()
        lst = []
        for _ in range(length):
            lst.append(self.read_pptr())
        return lst

reader = CoreSetReader(raw_core)
m_gameobject = reader.read_pptr()
m_enabled = reader.read_int()
m_script = reader.read_pptr()
m_name = reader.read_string()

product_id = reader.read_int()
exp_type = reader.read_int()
is_locked = reader.read_bool()
reader.align(4)

name_key = reader.read_string()
desc_key = reader.read_string()
contents_key = reader.read_string()
url_key = reader.read_string()
img_path = reader.read_string()

tiles = reader.read_pptr_list()
enemies = reader.read_pptr_list()

num_items = reader.read_int()
items = []
for _ in range(num_items):
    item_ptr = reader.read_pptr()
    qty = reader.read_int()
    items.append((item_ptr, qty))
    
heroes = reader.read_pptr_list()

num_skills = reader.read_int()
skills = []
for _ in range(num_skills):
    skill_ptr = reader.read_pptr()
    qty = reader.read_int()
    skills.append((skill_ptr, qty))
    
roles = reader.read_pptr_list()
titles = reader.read_pptr_list()
encounter_groups = reader.read_pptr_list()
encounters = reader.read_pptr_list()
terrain = reader.read_pptr_list()
extra_enemy_bonuses = reader.read_pptr_list()

# Adicionar Radagast e novos itens e skills
if (0, radagast_hero_pathid) not in heroes:
    heroes.append((0, radagast_hero_pathid))
existing_item_pathids = {iptr[1] for iptr, qty in items}
for item in items_mapping:
    if item["path_id"] not in existing_item_pathids:
        items.append(((0, item["path_id"]), 1))
existing_skill_pathids = {sptr[1] for sptr, qty in skills}
for skill in skills_mapping:
    if skill["path_id"] not in existing_skill_pathids:
        skills.append(((0, skill["path_id"]), 1))

# Reescrever
writer = BinaryWriter()
writer.write_pptr(*m_gameobject)
writer.write_int(m_enabled)
writer.write_pptr(*m_script)
writer.write_string(m_name)
writer.write_int(product_id)
writer.write_int(exp_type)
writer.write_bool(is_locked)
writer.align(4)
writer.write_string(name_key)
writer.write_string(desc_key)
writer.write_string(contents_key)
writer.write_string(url_key)
writer.write_string(img_path)
writer.write_pptr_list(tiles)
writer.write_pptr_list(enemies)

writer.write_int(len(items))
for item_ptr, qty in items:
    writer.write_pptr(*item_ptr)
    writer.write_int(qty)
    
writer.write_pptr_list(heroes)

writer.write_int(len(skills))
for skill_ptr, qty in skills:
    writer.write_pptr(*skill_ptr)
    writer.write_int(qty)
    
writer.write_pptr_list(roles)
writer.write_pptr_list(titles)
writer.write_pptr_list(encounter_groups)
writer.write_pptr_list(encounters)
writer.write_pptr_list(terrain)
writer.write_pptr_list(extra_enemy_bonuses)

core_set_obj.set_raw_data(bytes(writer.data))
print("  ProductModel (Core Set) atualizado!")

# Salvar arquivo
saved_data = shared0_file.save()
with open(file_shared0, "wb") as f_out:
    f_out.write(saved_data)
print("  sharedassets0.assets salvo com sucesso!")


# 3. Modificar resources.assets (Texturas)
print("\n3. Modificando resources.assets...")
env_resources = UnityPy.load(file_resources)
resources_file = list(env_resources.files.values())[0]

# Clone Beorn_Icon (PathID 101) para Radagast_Icon (999100)
new_icon = copy.copy(resources_file.objects[101])
new_icon.path_id = 999100
data_icon = new_icon.read()
data_icon.m_Name = "Radagast_Icon"
data_icon.set_image(Image.open(img_icon_path))
data_icon.save()
resources_file.objects[999100] = new_icon
print("  Textura Radagast_Icon clonada e injetada com sucesso!")

# Clone Beorn_Portrait (PathID 364) para Radagast_Portrait (999101)
new_portrait = copy.copy(resources_file.objects[364])
new_portrait.path_id = 999101
data_portrait = new_portrait.read()
data_portrait.m_Name = "Radagast_Portrait"
data_portrait.set_image(Image.open(img_portrait_path))
data_portrait.save()
resources_file.objects[999101] = new_portrait
print("  Textura Radagast_Portrait clonada e injetada com sucesso!")

# Salvar arquivo resources.assets
saved_data = resources_file.save()
with open(file_resources, "wb") as f_out:
    f_out.write(saved_data)
print("  resources.assets salvo com sucesso!")


# 4. Modificar globalgamemanagers (ResourceManager)
print("\n4. Modificando globalgamemanagers...")
env_ggm = UnityPy.load(file_ggm)
ggm_file = list(env_ggm.files.values())[0]

res_manager = None
for obj in ggm_file.objects.values():
    if obj.type.name == "ResourceManager":
        res_manager = obj
        break

if not res_manager:
    print("  ERRO: ResourceManager não encontrado no globalgamemanagers!")
    exit(1)

tt = res_manager.read_typetree()
container = tt["m_Container"]

# Mapear novas rotas no container
new_routes = [
    # Texturas
    ("textures_runtime/heroes/icon/radagast_icon", {"m_FileID": 7, "m_PathID": 999100}),
    ("textures_runtime/heroes/portrait/radagast_portrait", {"m_FileID": 7, "m_PathID": 999101}),
    # HeroModel
    ("databasemodels/heroes/18_radagast", {"m_FileID": 12, "m_PathID": 999100}),
]

# Skills
for skill in skills_mapping:
    route = f"databasemodels/skill/{skill['name'].lower()}"
    new_routes.append((route, {"m_FileID": 12, "m_PathID": skill["path_id"]}))

# Items
for item in items_mapping:
    route = f"databasemodels/items/{item['name'].lower()}"
    new_routes.append((route, {"m_FileID": 12, "m_PathID": item["path_id"]}))

for path, pptr in new_routes:
    # Evitar duplicados se rodar múltiplas vezes sem restaurar
    if not any(entry[0] == path for entry in container):
        container.append([path, pptr])

tt["m_Container"] = container
res_manager.save_typetree(tt)

# Salvar globalgamemanagers
saved_data = ggm_file.save()
with open(file_ggm, "wb") as f_out:
    f_out.write(saved_data)
print("  globalgamemanagers salvo com sucesso!")

print("\n=== PROCESSO DE INJEÇÃO CONCLUÍDO COM SUCESSO! ===")
