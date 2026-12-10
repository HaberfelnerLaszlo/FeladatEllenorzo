using FeladatLibrary.Data;
using FeladatLibrary.Models;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FeladatLibrary.Services
{
	public interface ITanuloService
	{
		Task<List<Tanulo>> GetTanulok();
		Task<Tanulo> GetTanulo(Guid id);
		Task<List<TanuloSync>> GetTanulokToIds();
		Task<List<TanuloSync>> GetTanulokToIds(string osztaly);
		Task<MainResponse> CreateTanulo(Tanulo tanulo);
		Task<MainResponse> UpdateTanulo(Guid id, Tanulo tanulo);
		Task<MainResponse> DeleteTanulo(Guid id);
		/// <summary>Tanuló áthelyezése másik csoportba, a pontjaival együtt.</summary>
		Task<MainResponse> Athelyez(Guid tanuloId, Guid csoportId);
		/// <summary>Tanévzárás: szerveroldali mentés, majd minden tanuló és pont törlése.</summary>
		Task<MainResponse> TanevZaras();
	}
}
