using Data_Api.Data;

using Microsoft.EntityFrameworkCore;

namespace Data_Api.Services
{
    //public class TanuloService(FeladatSQL feladatSQL)
     public class TanuloService(FeladatSQL db,Settings settings)
   {
        //readonly FeladatSQL _db = db;
        readonly FeladatSQL _db = db;
        readonly Settings _settings = settings;
        readonly MainResponse response = new();
        public async Task<MainResponse> GetTanulok()
        {
            response.Clear();
            try
            {
                var tanulok = await _db.Tanulok.Include(t => t.Pontok).Include(t => t.Hibak).Include(t => t.Hianyok).Include(t => t.Szorgalmik).ToListAsync();
                if (tanulok == null)
                {
                    response.ErrorMessage = "Nincs tanuló tárolva.";
                    response.IsSuccess = false;
                    return response;
                }
                else
                {
                    response.IsSuccess = true;
                    response.Content = tanulok;
                    return response;
                }
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
         public async Task<MainResponse> GetTanulokToIds()
        {
            response.Clear();
            try
            {
                var tanulok = await _db.Tanulok.Select(t => new TanuloSync {Id= t.Id, LastModify= t.LastModify }).ToListAsync();
                if (tanulok == null)
                {
                    response.ErrorMessage = "Nincs tanuló tárolva.";
                    response.IsSuccess = false;
                    return response;
                }
                else
                {
                    response.IsSuccess = true;
                    response.Content = tanulok;
                    return response;
                }
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
         public async Task<MainResponse> GetTanulokToIds(string osztaly)
        {
            response.Clear();
            try
            {
                var tanulok = await _db.Tanulok.Where(t=>t.Osztaly==osztaly).Select(t=> new TanuloSync { Id = t.Id, LastModify = t.LastModify }).ToListAsync();
                if (tanulok == null)
                {
                    response.ErrorMessage = "Nincs tanuló tárolva.";
                    response.IsSuccess = false;
                    return response;
                }
                else
                {
                    response.IsSuccess = true;
                    response.Content = tanulok;
                    return response;
                }
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
       public async Task<MainResponse> GetTanulo(Guid id)
        {
            response.Clear();
            try
            {
                var tanulo = await _db.Tanulok.FindAsync(id);
                if (tanulo == null)
                {
                    response.ErrorMessage = "Nem található a tanuló.";
                    response.IsSuccess = false;
                    return response;
                }
                else
                {
                    response.IsSuccess = true;
                    response.Content = tanulo;
                    return response;
                }
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
       public async Task<MainResponse> GetTanuloData(Guid id)
        {
            response.Clear();
            try
            {
                var tanulo = await _db.Tanulok.FirstOrDefaultAsync(t => t.Id== id);
                if (tanulo == null)
                {
                    response.ErrorMessage = "Nem található a tanuló.";
                    response.IsSuccess = false;
                    return response;
                }
                var osztaly = tanulo.Osztaly;
                var minimumPont = await _db.Tanulok.Where(t => t.Osztaly == osztaly).MinAsync(t => t.Pont);
                var maximumPont = await _db.Tanulok.Where(t => t.Osztaly == osztaly).MaxAsync(t => t.Pont);
                var averagePont = await _db.Tanulok.Where(t => t.Osztaly == osztaly).AverageAsync(t => t.Pont);
                TanuloData tanuloData = new()
                {
                    Id = tanulo.Id,
                    Atlag = averagePont,
                    PontSzam = tanulo.Pont,
                    Min = minimumPont,
                    Max = maximumPont,
                    Pontok = [.. _db.Pontok.Where(p => p.TanuloId == tanulo.Id && !p.IsDeleted).OrderByDescending(p => p.Datum).Take(20)]
                };
                response.IsSuccess = true;
                response.Content = tanuloData;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public  async Task<MainResponse> TanuloBeiratkozas(string TanuloId, string CsoportId)
        {
            response.Clear();
            try
            {
                _db.Beiratkozasok.Add(new Beiratkozas
                {
                    TanuloId = Guid.Parse(TanuloId),
                    CsoportId = Guid.Parse(CsoportId)
                });
                await _db.SaveChangesAsync();
                response.Content = "Sikeres beiratkozás.";
                response.IsSuccess = true;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        /// <summary>
        /// A tanulót másik csoportba helyezi. A pontok a tanulóhoz (TanuloId) tartoznak, így változatlanul vele mennek.
        /// </summary>
        public async Task<MainResponse> TanuloAthelyezes(Guid tanuloId, Guid ujCsoportId)
        {
            response.Clear();
            try
            {
                var tanulo = await _db.Tanulok.Include(t => t.Csoportok).FirstOrDefaultAsync(t => t.Id == tanuloId);
                if (tanulo == null)
                {
                    response.ErrorMessage = "Nem található a tanuló.";
                    response.IsSuccess = false;
                    return response;
                }
                var csoport = await _db.Csoportok.FirstOrDefaultAsync(c => c.Id == ujCsoportId);
                if (csoport == null)
                {
                    response.ErrorMessage = "Nem található a cél csoport.";
                    response.IsSuccess = false;
                    return response;
                }
                if (tanulo.Osztaly == ujCsoportId.ToString())
                {
                    response.ErrorMessage = "A tanuló már ebben a csoportban van.";
                    response.IsSuccess = false;
                    return response;
                }
                tanulo.Osztaly = ujCsoportId.ToString();
                tanulo.Csoportok.Clear();
                tanulo.Csoportok.Add(csoport);
                _db.Beiratkozasok.RemoveRange(await _db.Beiratkozasok.Where(b => b.TanuloId == tanuloId).ToListAsync());
                _db.Beiratkozasok.Add(new Beiratkozas { TanuloId = tanuloId, CsoportId = ujCsoportId });
                // A LastModify alapján veszi észre a kliens szinkron a változást.
                tanulo.LastModify = DateTime.Now;
                await _db.SaveChangesAsync();
                _settings.LastModify = DateTime.Now;
                response.Content = $"{tanulo.Name} áthelyezve: {csoport.Name}.";
                response.IsSuccess = true;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> CreateTanulo(Tanulo tanulo)
        {
            response.Clear();
            try
            {
                _db.Tanulok.Add(tanulo);
                if(tanulo.Csoportok != null && tanulo.Csoportok.Count > 0)
                {
                    foreach (var csoport in tanulo.Csoportok)
                    {
                        var beiratkozas = new Beiratkozas
                        {
                            TanuloId = tanulo.Id,
                            CsoportId = csoport.Id
                        };
                        _db.Beiratkozasok.Add(beiratkozas);
                    }
                }
                await _db.SaveChangesAsync();
                _settings.LastModify = DateTime.Now;
                response.Content = "Sikeres mentés.";
                response.IsSuccess = true;
                return response;
            }
            catch (Exception ex)
            {
                response.IsSuccess = false;
                response.ErrorMessage = ex.Message;
                return response;
            }
        }
        public async Task<MainResponse> UpdateTanulo(Guid id, Tanulo tanulo)
        {
            response.Clear();
            try
            {
                if (id != tanulo.Id)
                {
                    response.ErrorMessage = "Az azonosító nem egyezik.";
                    response.IsSuccess = false;
                    return response;
                }
                var existing = await _db.Tanulok.FindAsync(id);
                if (existing == null)
                {
                    response.ErrorMessage = "Nem található a tanuló.";
                    response.IsSuccess = false;
                    return response;
                }
                // Az összpontszámot (Pont) csak a pontműveletek módosíthatják, a klienstől kapott értéket nem vesszük át.
                existing.Name = tanulo.Name;
                existing.Osztaly = tanulo.Osztaly;
                existing.LastModify = DateTime.Now;
                await _db.SaveChangesAsync();
                response.Content = "Sikeres módosítás.";
                response.IsSuccess = true;
                _settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.IsSuccess = false;
                response.ErrorMessage = ex.Message;
                return response;
            }
        }
        public async Task<MainResponse> DeleteTanulo(Guid id)
        {
            response.Clear();
            try
            {
                var tanulo = await _db.Tanulok.FindAsync(id);
                if (tanulo == null)
                {
                    response.ErrorMessage = "Nem található a tanuló.";
                    response.IsSuccess = false;
                    return response;
                }
                _db.Tanulok.Remove(tanulo);
                await _db.SaveChangesAsync();
                response.Content = "Sikeres törlés.";
                response.IsSuccess = true;
                _settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.IsSuccess = false;
                response.ErrorMessage = ex.Message;
                return response;
            }
        }

        internal async Task<MainResponse> GetTanulokNewYear()
        {
            response.Clear();
            try
            {
                var tanulok = await _db.Tanulok.ToListAsync();
                foreach (var tanulo in tanulok)
                {
                    tanulo.Pont = 20;
                    tanulo.LastModify = DateTime.Now;
                }
                _db.Pontok.RemoveRange(_db.Pontok);
                _db.HibasFeladatok.RemoveRange(_db.HibasFeladatok);
                _db.FeladatHianyok.RemoveRange(_db.FeladatHianyok);
                _db.Szorgalmik.RemoveRange(_db.Szorgalmik);
                // Egyetlen mentés: a korábbi második SaveChanges mindig 0-t adott, ezért hibát jelzett.
                var resp = await _db.SaveChangesAsync();
                if(resp > 0)
                {
                    _settings.LastModify = DateTime.Now;
                    response.Content = "Sikeres új tanév kezdése.";
                    response.IsSuccess = true;
                    return response;
                }
                else
                {
                    response.ErrorMessage = "Nem volt adatváltozás.";
                    response.IsSuccess = false;
                    return response;
                }
            }
            catch (Exception ex)
            {
                response.IsSuccess = false;
                response.ErrorMessage = ex.Message;
                return response;
            }
        }
    }
}
