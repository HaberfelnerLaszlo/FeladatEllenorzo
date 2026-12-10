using CommunityToolkit.Maui;

using FeladatEllenorzo_CP.Services;

using FeladatLibrary.Data;
using FeladatLibrary.Models;
using FeladatLibrary.Services;

using Microsoft.Graph.Models;

using System.Text.Json;
using System.Threading.Tasks;

namespace FeladatEllenorzo_CP
{
    internal class InitializeTanuloData(GlobalData globalData, IGraphService graphService)
    {
        readonly GlobalData _data = globalData;
        readonly IGraphService _graphService = graphService;
        private List<Tanulo> tanulok = [];
        public async Task NewTanulok(EducationClass @class)
        {
            TanuloService tanuloService = new(_data);
            var localTanulok = await tanuloService.GetTanulok();
            try
            {
                 var tagok = await _graphService.GetMembers(@class.Id);
                if (tagok != null)
                {
                    foreach (var tag in tagok.Value.Where(t => t.PrimaryRole != EducationUserRole.Teacher))
                    {
                        if(!localTanulok.Exists(t => t.Id == Guid.Parse(tag.Id)))
                        {
                            await tanuloService.CreateTanulo(new Tanulo
                            {
                                Id = Guid.Parse(tag.Id),
                                Name = tag.DisplayName,
                                Osztaly = @class.Id,
                                Pont = 20,
                                Csoportok = [new Csoport { Id = Guid.Parse(@class.Id), Name = @class.DisplayName }],
                                LastModify = DateTime.Now
                            });
                        }
                    }
                }

            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task InitTanuloData(List<EducationClass> classes) 
        {
            if (classes is null || classes.Count == 0)
            {
                return;
            }
            foreach (var item in classes)
            {
                var tagok = await _graphService.GetMembers(item.Id);
                if (tagok != null)
                {
                    foreach (var tag in tagok.Value.Where(t => t.PrimaryRole != EducationUserRole.Teacher))
                    {
                        tanulok.Add(new Tanulo
                        {
                            Id = Guid.Parse(tag.Id),
                            Name = tag.DisplayName,
                            Osztaly = item.Id,
                            Pont = 20,
                            Csoportok  = [new Csoport{ Id = Guid.Parse(item.Id), Name = item.DisplayName }],
                            LastModify = DateTime.Now
                        });
                    }
                }
            }
            if(tanulok.Count == 0)
            {
                Console.WriteLine("Hiba: Nincs tanuló az osztályokban!");
                return;
            }
            else
            {
                // await nélkül párhuzamosan futott, a hívók pedig még egyszer meghívták -> dupla létrehozás
                await CreateTanulok();
            }

        }
        private async Task CreateTanulok()
        {
            TanuloService tanuloService = new(_data);
            foreach (var item in tanulok)
            {
                var response = await tanuloService.CreateTanulo(item);
                if (!response.IsSuccess)
                {
                    Console.WriteLine($"Hiba: {response.ErrorMessage} tanuloId: {item.Id}, név: {item.Name}");
                }
            }
        }
        public static string CachePath => Path.Combine(FileSystem.AppDataDirectory, "tanulok.json");

        /// <summary>Tanévzárás után: a helyi gyorsítótár törlése, majd a tanulók újra létrehozása a Teams osztályokból 20 ponttal.</summary>
        public async Task UjTanevInditasa(List<EducationClass> classes)
        {
            if (File.Exists(CachePath)) File.Delete(CachePath);
            tanulok.Clear();
            await SetupTanuloData(classes);
        }

        public async Task SetupTanuloData(List<EducationClass> classes)
        {
            TanuloService tanuloService = new TanuloService(_data);
            string path = CachePath;
            string json = "";
            if (File.Exists(path))
            {
                json = File.ReadAllText(path);
                if (string.IsNullOrEmpty(json)) //INFO: Üres fájl
                {
                    await InitTanuloData(classes);
                }
                else 
                { 
                    tanulok = JsonSerializer.Deserialize<List<Tanulo>>(json) ?? [];
                    if (tanulok.Count == 0)
                    {
                        tanulok = await tanuloService.GetTanulok();
                        if (tanulok.Count == 0)
                        {
                            await InitTanuloData(classes);
                        }
                    }
                    else
                    {
                        var data = await tanuloService.GetTanulokToIds();
                        if (data == null || data.Count == 0)
                        {
                            // Üres szerver (pl. tanévzárás után): a helyi gyorsítótárat NEM töltjük vissza,
                            // mert az az előző év tanulóit és pontjait hozná vissza. Újraépítés a Teams osztályokból, 20 ponttal.
                            tanulok.Clear();
                            await InitTanuloData(classes);
                            data = await tanuloService.GetTanulokToIds();
                            if (data == null || data.Count == 0)
                            {
                                Console.WriteLine("Hiba: Nem tudok felvenni tanulot az adatbázisba!");
                                return;
                            }
                        }
                        // A szerveren már nem létező tanulók (törölt / új tanév) kikerülnek a helyi listából.
                        tanulok.RemoveAll(t => !data.Exists(d => d.Id == t.Id));
                        foreach (var item in data)
                        {
                            if (tanulok.Exists(t => t.Id == item.Id)) 
                            { 
                                var tanulo = tanulok.Find(t => t.Id == item.Id);
                                if (tanulo.LastModify != item.LastModify)
                                {
                                    tanulok.Remove(tanulo);
                                    tanulo = await tanuloService.GetTanulo(item.Id);
                                    tanulok.Add(tanulo);
                                }
                            }
                            else
                            {
                                var tanulo = await tanuloService.GetTanulo(item.Id);
                                if (tanulo != null)
                                {
                                    tanulok.Add(tanulo);
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                tanulok = await tanuloService.GetTanulok();
                // A File.Create nyitva hagyta a fájlt, így a lenti WriteAllText IOException-t dobott; a WriteAllText úgyis létrehozza.
                if (tanulok.Count == 0)
                {
                    await InitTanuloData(classes);
                }
            }
            json = JsonSerializer.Serialize(tanulok);
            if (string.IsNullOrEmpty(json))
            {
                Console.WriteLine($"JSON serialization failed. TanuloData: tanulok száma: {tanulok.Count} fő");
                return;
            }
            File.WriteAllText(path, json);
        }
    }
}