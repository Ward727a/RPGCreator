using ProjectMetaData = RPGCreator.SDK.AssetsPre.MetaData.ProjectMetaData;

namespace RPGCreator.SDK.Projects;

public interface IBaseProject
{
    ProjectMetaData MetaData { get; }
}