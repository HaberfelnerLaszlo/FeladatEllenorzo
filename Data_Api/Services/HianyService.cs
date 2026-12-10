using Data_Api.Data;

using Microsoft.EntityFrameworkCore;

namespace Data_Api.Services
{
    public class HianyService(FeladatSQL db, Settings settings)
    {
        MainResponse response = new MainResponse();

        public async Task<List<FeladatHiany>> GetFeladatHianyok()
        {
            return await db.FeladatHianyok.ToListAsync();
        }
        public List<FeladatHiany> GetFeladatHianyByFeladat(Guid feladatId)
        {
            return [.. db.FeladatHianyok.Where(h => h.FeladatId == feladatId)];
        }
        public async Task<MainResponse> GetFeladatHianyByOsztaly_Ma(string osztaly)
        {
            response.Clear();
            var hianyok = await db.Tanulok.Where(t=>t.Osztaly==osztaly)
                                                            .Include(h=>h.Hianyok.Where(h=>h.Datum==DateTime.Today))
                                                            .ToListAsync();
            if (hianyok == null)
            {
                response.ErrorMessage = "Nincs hibás feladat.";
                response.IsSuccess = false;
                return response;
            }
            else
            {
                response.IsSuccess = true;
                response.Content = hianyok;
            }
            return response;
        }
        public async Task<MainResponse> GetFeladatHianyByMa()
        {
            response.Clear();
            // Egy lekérdezés (N+1 helyett); egy tanuló minden mai hiánya megjelenik, nem csak az utolsó.
            var tanulok = await db.Tanulok
                .Where(t => t.Hianyok.Any(h => h.Datum == DateTime.Today))
                .Include(t => t.Hianyok.Where(h => h.Datum == DateTime.Today))
                .AsNoTracking()
                .ToListAsync();
            if (tanulok == null||tanulok.Count == 0)
            {
                response.ErrorMessage = "Mai napra nincs hiány.";
                response.IsSuccess = false;
                return response;
            }
            else
            {
                response.IsSuccess = true;
                response.Content = tanulok;
            }
            return response;
        }
        public async Task<MainResponse> GetFeladatHianyByOsztaly_Datum(string osztaly, string date)
        {
            response.Clear();
            var hianyok = await db.Tanulok.Where(t=>t.Osztaly==osztaly)
                                                            .Include(h=>h.Hianyok.Where(h=>h.Datum==DateTime.Parse(date)))
                                                            .ToListAsync();
            if (hianyok == null)
            {
                response.ErrorMessage = "Nincs hibás feladat.";
                response.IsSuccess = false;
                return response;
            }
            else
            {
                response.IsSuccess = true;
                response.Content = hianyok;
            }
            return response;
        }
        public async Task<MainResponse> GetFeladatHianytByDatum(string date)
        {
            response.Clear();
            var hianyok = await db.Tanulok.Include(h=>h.Hianyok.Where(h=>h.Datum==DateTime.Parse(date))).ToListAsync();
            if (hianyok == null)
            {
                response.ErrorMessage = "Nincs hibás feladat.";
                response.IsSuccess = false;
                return response;
            }
            else
            {
                response.IsSuccess = true;
                response.Content = hianyok;
            }
            return response;
        }
        public async Task<MainResponse> CreateFeladatHiany(FeladatHiany hiany)
        {
            response.Clear();
            try
            {
                // Ugyanarra a feladatra ne lehessen kétszer hiányt (és -2 pontot) rögzíteni.
                if (hiany.FeladatId != Guid.Empty)
                {
                    var meglevo = await db.FeladatHianyok.FirstOrDefaultAsync(h => h.TanuloId == hiany.TanuloId && h.FeladatId == hiany.FeladatId);
                    if (meglevo != null)
                    {
                        response.IsSuccess = true;
                        response.Content = meglevo;
                        return response;
                    }
                }
                db.FeladatHianyok.Add(hiany);
                hiany.FeladatNev ??= string.Empty;
                var jegyzet = string.IsNullOrWhiteSpace(hiany.FeladatNev)
                    ? hiany.FeladatId.ToString()
                    : $"Lecke hiány: {hiany.FeladatNev} ; {hiany.FeladatId}";
                db.Pontok.Add(new Pont() { TanuloId = hiany.TanuloId, Jegyzet = jegyzet, PontSzam = -2, PontTipus = PontTipus.Lecke });
                var tanulo = db.Tanulok.FirstOrDefault(t => t.Id == hiany.TanuloId);
                if (tanulo != null) tanulo.Pont -= 2;
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                response.Content = hiany;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> UpdateFeladatHiany(int id, FeladatHiany hiany)
        {
            try
            {
                response.Clear();
                if (id != hiany.Id)
                {
                    response.ErrorMessage = "Nem egyezik az azonosító.";
                    response.IsSuccess = false;
                    return response;
                }
                db.Entry(hiany).State = EntityState.Modified;
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                response.Content = hiany;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> DeleteFeladatHiany(int id)
        {
            response.Clear();
            try
            {
                var feladatHiany = await db.FeladatHianyok.FindAsync(id);
                if (feladatHiany == null)
                {
                    response.ErrorMessage = "Nincs ilyen hibás feladat.";
                    response.IsSuccess = false;
                    return response;
                }
                db.FeladatHianyok.Remove(feladatHiany);
                var torlesJegyzet = string.IsNullOrWhiteSpace(feladatHiany.FeladatNev)
                    ? "Lecke hiány törlés ID: " + feladatHiany.FeladatId.ToString()
                    : $"Lecke hiány törlés: {feladatHiany.FeladatNev} ; {feladatHiany.FeladatId}";
                db.Pontok.Add(new Pont() { TanuloId = feladatHiany.TanuloId, Jegyzet = torlesJegyzet, PontSzam = 2, PontTipus = PontTipus.Lecke });
                var tanulo= db.Tanulok.FirstOrDefault(t => t.Id == feladatHiany.TanuloId);
                if (tanulo != null) tanulo.Pont += 2;
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> DeleteFeladatHianyByTanulo(Guid id)
        {
            response.Clear();
            try
            {
                var hianyok = await db.FeladatHianyok.Where(h => h.TanuloId == id).ToListAsync();
                if (hianyok == null)
                {
                    response.ErrorMessage = "Nincs ilyen hibás feladat.";
                    response.IsSuccess = false;
                    return response;
                }
                db.FeladatHianyok.RemoveRange(hianyok);
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> DeleteFeladatHianyByOsztaly(string osztaly)
        {
            response.Clear();
            try
            {
                var hianyok = await db.FeladatHianyok.Where(h => h.Osztaly == osztaly).ToListAsync();
                if (hianyok == null)
                {
                    response.ErrorMessage = "Nincs ilyen hibás feladat.";
                    response.IsSuccess = false;
                    return response;
                }
                db.FeladatHianyok.RemoveRange(hianyok);
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> DeleteFeladatHianyByDatum(string date)
        {
            response.Clear();
            try
            {
                var hianyok = await db.FeladatHianyok.Where(h => h.Datum == DateTime.Parse(date)).ToListAsync();
                if (hianyok == null)
                {
                    response.ErrorMessage = "Nincs ilyen hibás feladat.";
                    response.IsSuccess = false;
                    return response;
                }
                db.FeladatHianyok.RemoveRange(hianyok);
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> DeleteFeladatHianyByOsztalyDatum(string osztaly, string date)
        {
            response.Clear();
            try
            {
                var hianyok = await db.FeladatHianyok.Where(h => h.Osztaly == osztaly && h.Datum == DateTime.Parse(date)).ToListAsync();
                if (hianyok == null)
                {
                    response.ErrorMessage = "Nincs ilyen hibás feladat.";
                    response.IsSuccess = false;
                    return response;
                }
                db.FeladatHianyok.RemoveRange(hianyok);
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> DeleteAllFeladatHiany()
        {
            response.Clear();
            try
            {
                var hianyok = await db.FeladatHianyok.ToListAsync();
                if (hianyok == null)
                {
                    response.ErrorMessage = "Nincsenek hibás feladatok.";
                    response.IsSuccess = false;
                    return response;
                }
                db.FeladatHianyok.RemoveRange(hianyok);
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
        public async Task<MainResponse> DeleteClassFeladatHiany(string osztaly, string date)
        {
            response.Clear();
            try
            {
                var hianyok = await db.FeladatHianyok.Where(h => h.Osztaly == osztaly && h.Datum == DateTime.Parse(date)).ToListAsync();
                if (hianyok == null)
                {
                    response.ErrorMessage = $"Nincsenek a {osztaly} hibás feladatai.";
                    response.IsSuccess = false;
                    return response;
                }
                db.FeladatHianyok.RemoveRange(hianyok);
                await db.SaveChangesAsync();
                response.IsSuccess = true;
                settings.LastModify = DateTime.Now;
                return response;
            }
            catch (Exception ex)
            {
                response.ErrorMessage = ex.Message;
                response.IsSuccess = false;
                return response;
            }
        }
    }
}
