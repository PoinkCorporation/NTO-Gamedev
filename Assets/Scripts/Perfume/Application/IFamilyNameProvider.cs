using System.Collections.Generic;

public interface IFamilyNameProvider
{
    string GetDisplayName(ScentFamily family);
    string Join(IReadOnlyCollection<ScentFamily> families);
}
