"""Regenerate faction issue and selectable field kits from the siege job roster.
Run after build_assault_loadouts.py. Existing job IDs stay stable for saved characters.
"""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[3]
PROTOS = ROOT/'Resources/Prototypes/_DarkestHour'
# Explicit parents preserve equipment, access, tablets, drop gear and storage from each service.
PARENTS = {
    'DHCarrierArtillerist': 'DHCarrierArtilleristGear',
    'DHCarrierAttackPilot': 'DHCarrierAttackPilotGear',
    'DHCarrierCaptain': 'DHCarrierCaptainGear',
    'DHCarrierEWOfficer': 'DHCarrierEWOfficerGear',
    'DHCarrierOperationCommander': 'DHCarrierOperationCommanderGear',
    'DHCarrierPilot': 'DHCarrierPilotGear',
    'DHCarrierScoutOfficer': 'DHCarrierScoutOfficerGear',
    'DHCarrierSupportOfficer': 'DHCarrierSupportOfficerGear',
    'DHCarrierTechnician': 'DHCarrierTechnicianGear',
    'DHEKAPCCommander': 'DHEKSergeantGear',
    'DHEKAPCCrew': 'DHEKRiflemanGear',
    'DHEKArtillerist': 'DHEKRiflemanGear',
    'DHEKAttackPilot': 'DHEKPilotGear',
    'DHEKEWOfficer': 'DHEKQuartermasterGear',
    'DHEKEngineer': 'DHEKEngineerGear',
    'DHEKEngineeringOfficer': 'DHEKEngineerGear',
    'DHEKFieldArtillerist': 'DHEKRiflemanGear',
    'DHEKFlamer': 'DHEKFlamerGear',
    'DHEKInfantryOfficer': 'DHEKSergeantGear',
    'DHEKMachinegunner': 'DHEKMachinegunnerGear',
    'DHEKMedic': 'DHEKMedicGear',
    'DHEKMortarOperator': 'DHEKRiflemanGear',
    'DHEKPilot': 'DHEKPilotGear',
    'DHEKPlatoonCommander': 'DHEKPlatoonCommanderGear',
    'DHEKQuartermaster': 'DHEKQuartermasterGear',
    'DHEKRifleman': 'DHEKRiflemanGear',
    'DHEKScoutOfficer': 'DHEKScoutOfficerGear',
    'DHEKSergeant': 'DHEKSergeantGear',
    'DHEKSupportOfficer': 'DHEKQuartermasterGear',
    'DHEKTankCommander': 'DHEKSergeantGear',
    'DHEKTankCrew': 'DHEKRiflemanGear',
    'DHEKTechnician': 'DHEKEngineerGear',
    'DHEKTransportCaptain': 'DHEKPlatoonCommanderGear',
    'DHEKWeaponsSpecialist': 'DHEKMachinegunnerGear',
    'DHGarrisonAAGunner': 'DHGarrisonAAGunnerGear',
    'DHGarrisonAPCCommander': 'DHGarrisonAPCCommanderGear',
    'DHGarrisonAPCCrew': 'DHGarrisonAPCCrewGear',
    'DHGarrisonArtilleryOfficer': 'DHGarrisonArtilleryOfficerGear',
    'DHGarrisonCommander': 'DHGarrisonCommanderGear',
    'DHGarrisonEWOfficer': 'DHGarrisonRadioTechnicianGear',
    'DHGarrisonEngineeringOfficer': 'DHGarrisonSapperGear',
    'DHGarrisonFieldArtillerist': 'DHGarrisonFieldArtilleristGear',
    'DHGarrisonFlamer': 'DHGarrisonFlamerGear',
    'DHGarrisonInfantryOfficer': 'DHGarrisonOfficerGear',
    'DHGarrisonMachinegunner': 'DHGarrisonMachinegunnerGear',
    'DHGarrisonMedic': 'DHGarrisonMedicGear',
    'DHGarrisonMortarCommander': 'DHGarrisonMortarCommanderGear',
    'DHGarrisonMortarOperator': 'DHGarrisonMortarOperatorGear',
    'DHGarrisonOfficer': 'DHGarrisonOfficerGear',
    'DHGarrisonQuartermaster': 'DHGarrisonQuartermasterGear',
    'DHGarrisonRadioTechnician': 'DHGarrisonRadioTechnicianGear',
    'DHGarrisonRifleman': 'DHGarrisonRiflemanGear',
    'DHGarrisonSapper': 'DHGarrisonSapperGear',
    'DHGarrisonScoutOfficer': 'DHGarrisonScoutOfficerGear',
    'DHGarrisonSniper': 'DHGarrisonSniperGear',
    'DHGarrisonSupportOfficer': 'DHGarrisonArtilleryOfficerGear',
    'DHGarrisonTankCommander': 'DHGarrisonTankCommanderGear',
    'DHGarrisonTankCrew': 'DHGarrisonTankCrewGear',
    'DHImperialQuartermaster': 'DHImperialQuartermasterGear',
    'DHMarineAPCCommander': 'DHMarineAPCCommanderGear',
    'DHMarineAPCCrew': 'DHMarineAPCCrewGear',
    'DHMarineCombatEngineer': 'DHImperialRiflemanGear',
    'DHMarineCommander': 'DHImperialCommanderGear',
    'DHMarineFieldArtillerist': 'DHMarineFieldArtilleristGear',
    'DHMarineFieldMedic': 'DHImperialFieldMedicGear',
    'DHMarineMachinegunner': 'DHImperialMachinegunnerGear',
    'DHMarineMortarCommander': 'DHMarineMortarCommanderGear',
    'DHMarineMortarOperator': 'DHMarineMortarOperatorGear',
    'DHMarineRifleman': 'DHImperialRiflemanGear',
    'DHMarineSquadLeader': 'DHMarineSquadLeaderGear',
    'DHMarineTankCommander': 'DHMarineTankCommanderGear',
    'DHMarineTankCrew': 'DHMarineTankCrewGear',
    'DHMarineWeaponsSpecialist': 'DHImperialWeaponsSpecialistGear',
}

KITS = {
    'Command': ('General', 'Magazine', 'Medical'),
    'Medical': ('Medical', 'General', 'Tool'),
    'Engineer': ('Tool', 'General', 'Grenade'),
    'Support': ('Tool', 'Magazine', 'General'),
    'Infantry': ('Magazine', 'Grenade', 'General'),
    'Specialist': ('Grenade', 'Magazine', 'Tool'),
}
CAPTIONS = {
    'Command': ('Связь и управление', 'Command'),
    'Medical': ('Медицинская укладка', 'Medical'),
    'Engineer': ('Инженерная укладка', 'Engineering'),
    'Support': ('Снаряжение экипажа', 'Crew'),
    'Infantry': ('Стрелковая укладка', 'Infantry'),
    'Specialist': ('Специальное вооружение', 'Specialist'),
}


def branch(job):
    if job.endswith('Medic'):
        return 'Medical'
    if job.endswith(('Engineer','Sapper','EngineeringOfficer','Technician')):
        return 'Engineer'
    if job.endswith(('Sniper','WeaponsSpecialist','Flamer','AAGunner')):
        return 'Specialist'
    if job.endswith(('Rifleman','Machinegunner')):
        return 'Infantry'
    if job.endswith(('Commander','Captain','Officer','Sergeant','SquadLeader','Quartermaster')):
        return 'Command'
    return 'Support'


def main():
    out = ['# Generated by Tools/_DarkestHour/loadouts/service_kits.py\n']
    for side in ('Republic','Imperial','Onc'):
        for pouch in ('General','Magazine','Medical','Tool','Grenade'):
            out.append(f"""
- type: loadout
  id: DHKit{side}{pouch}
  storage:
    back:
    - DH{side}Pouch{pouch}
""")
        for role,choices in KITS.items():
            out.append(f"""
- type: loadoutGroup
  id: DHKit{side}{role}Choice
  name: dh-kit-{role.lower()}
  minLimit: 0
  maxLimit: 1
  loadouts:
""")
            out.extend(f'  - DHKit{side}{pouch}\n' for pouch in choices)

    for job,base in PARENTS.items():
        side = 'Onc' if job.startswith('DHEK') else 'Republic' if job.startswith('DHGarrison') else 'Imperial'
        role = branch(job)
        kit = 'DH'+side+'Clothing'
        gear = {}
        if side == 'Onc':
            gear['back'] = kit+'Backpack'+('Medic' if role=='Medical' else '')
            gear['gloves'] = kit+'HandsGlovesTactical'
            gear['jumpsuit'] = kit+'Uniform'+('Officer' if role=='Command' else 'Grey' if role=='Support' else 'Fatigues')
        if role == 'Engineer':
            gear['belt'] = kit+'BeltToolFilled'
            if side != 'Onc':
                gear['jumpsuit'] = kit+'UniformEngineer'
        elif role == 'Medical':
            gear['belt'] = kit+'BeltMedicFilled'
            if side != 'Onc':
                gear['jumpsuit'] = kit+'UniformMedic'
        elif role == 'Infantry':
            gear['belt'] = kit+('BeltWebbingAssault' if job.endswith('Machinegunner') else 'BeltMagazineBelt')
        elif role == 'Specialist':
            gear['belt'] = kit+'BeltWebbingAssault'
        elif role == 'Support':
            gear['belt'] = kit+'BeltGeneralBelt'
        elif job.endswith('Quartermaster') and side != 'Onc':
            gear['jumpsuit'] = kit+('UniformStaff' if side=='Republic' else 'UniformSupportOfficer')
        else:
            gear['belt'] = kit+('BeltWebbing' if job.endswith(('SquadLeader','Sergeant','GarrisonOfficer')) else 'BeltHandgunBelt')
        if job.endswith('EngineeringOfficer') and side == 'Onc':
            gear['jumpsuit'] = kit+'UniformOfficer'
        if job.startswith('DHGarrison') and job.endswith(('APCCrew','TankCrew','TankCommander','APCCommander')):
            gear['jumpsuit'] = kit+'UniformTanker'
        # Shared parent kits otherwise issue another profession's dogtags.
        if job in OWN_TAGS:
            tag = 'DHEKDogtags' if side=='Onc' else 'DHDogtags'
            gear['id'] = job+'ServiceTags'
            out.append(f"""
- type: entity
  parent: {tag}
  id: {job}ServiceTags
  suffix: {job}
  components:
  - type: PresetIdCard
    job: {job}
""")
        out.append(f"""
- type: startingGear
  parent: {base}
  id: {job}ServiceGear
  equipment:
""")
        out.extend(f'    {slot}: {item}\n' for slot,item in gear.items())
        groups = [f'DHKit{side}{role}Choice', 'DHLoadoutEyewear']
        if side == 'Onc' and role not in ('Medical', 'Engineer'):
            groups.append('DHLoadoutEKWebbingGroup')
        if side != 'Onc':
            groups += [f'DHLoadout{side}Head',f'DHLoadout{side}Mask']
            if role == 'Command':
                groups.append(f'DHLoadout{side}Command')
        if side == 'Imperial':
            groups.insert(0,'DHLoadoutRiftJump')
        groups.extend(['DHLoadoutPersonal','DHLoadoutFlasks','DHLoadoutKnife','DHLoadoutSmokables'])
        out.append(f"""
- type: roleLoadout
  id: Job{job}
  dhAfterStartingGear: true
  groups:
""")
        out.extend(f'  - {g}\n' for g in groups)
    (PROTOS/'Loadouts/service_kits.yml').write_text(''.join(out),'utf8')
    for i,language in enumerate(('ru-RU','en-US')):
        captions = [f'dh-kit-{key.lower()} = {label[i]}' for key,label in CAPTIONS.items()]
        captions += ['dh-set-republic-flamer = '+('Огнемёт РФЛ-М-13' if not i else 'RFL-M-13 incinerator'),
                     'dh-set-republic-flamer-desc = '+('Огнемёт и две запасные ёмкости с напалмом.' if not i else 'Incinerator and two spare napalm tanks.')]
        (ROOT/'Resources/Locale'/language/'_DarkestHour/service_kits.ftl').write_text('\n'.join(captions)+'\n','utf8')


OWN_TAGS = {
    'DHCarrierArtillerist',
    'DHCarrierAttackPilot',
    'DHCarrierCaptain',
    'DHCarrierPilot',
    'DHCarrierTechnician',
    'DHEKAPCCommander',
    'DHEKAPCCrew',
    'DHEKArtillerist',
    'DHEKAttackPilot',
    'DHEKEWOfficer',
    'DHEKEngineeringOfficer',
    'DHEKFieldArtillerist',
    'DHEKInfantryOfficer',
    'DHEKMortarOperator',
    'DHEKScoutOfficer',
    'DHEKSupportOfficer',
    'DHEKTankCommander',
    'DHEKTankCrew',
    'DHEKTechnician',
    'DHEKTransportCaptain',
    'DHEKWeaponsSpecialist',
    'DHGarrisonEWOfficer',
    'DHGarrisonEngineeringOfficer',
    'DHGarrisonInfantryOfficer',
    'DHGarrisonScoutOfficer',
    'DHGarrisonSupportOfficer',
    'DHMarineCombatEngineer',
    'DHMarineCommander',
    'DHMarineFieldMedic',
    'DHMarineMachinegunner',
    'DHMarineRifleman',
    'DHMarineWeaponsSpecialist',
}

if __name__ == '__main__':
    main()
