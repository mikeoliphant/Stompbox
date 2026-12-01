#include <iostream>
#include <filesystem>

#include "PluginFactory.h"


PluginFactory::PluginFactory()
{
}

void PluginFactory::AddPlugin(std::string name, CreatePluginFunction function)
{
	pluginMap[name] = function;

	allPluginList.push_back(name);
}

std::vector<std::string>& PluginFactory::GetAllPlugins()
{
	return allPluginList;
}

void PluginFactory::LoadAllPlugins()
{
	for (auto kv : pluginMap)
	{
		CreatePlugin(kv.first, kv.first);
	}
}


StompBox* PluginFactory::CreatePlugin(std::string const& name, std::string const& id)
{
	StompBox* component = FindPlugin(id);

	if (component != nullptr)
	{
		fprintf(stderr, "Plugin %s already loaded\n", id.c_str());

		return component;
	}

	auto iter = pluginMap.find(name);
	if (iter != pluginMap.end())
	{
		CreatePluginFunction func = iter->second;

		component = func(*this);

		component->Name.assign(name);
		component->ID.assign(id);

		loadedPlugins[component->ID] = component;

		fprintf(stderr, "Loaded Plugin %s\n", id.c_str());

		return component;
	}

	fprintf(stderr, "Plugin not found %s\n", id.c_str());

	return nullptr;
}

void PluginFactory::ReleasePlugin(std::string id)
{
	StompBox* component = FindPlugin(id);

	if (component != nullptr)
	{
		loadedPlugins.erase(id);

		fprintf(stderr, "Releasing Plugin %s\n", id.c_str());
	}
}

FileType& PluginFactory::GetFileType(const std::string& folderName, const std::vector<std::string>& fileExtensions)
{
	auto iter = fileTypes.find(folderName);

	if (iter != fileTypes.end())
		return *iter->second;

	auto& fileType = fileTypes[folderName];

	fileType = std::make_unique<FileType>(folderName, fileExtensions, dataBasePath);

	return *fileType;
}

bool PluginFactory::RescanFiles(const std::string& folderName)
{
	auto iter = fileTypes.find(folderName);

	if (iter == fileTypes.end())
		return false;

	FileType& fileType = *iter->second;

	// Each file parameter of the folder and the name of its file: indices move when files are added

	std::vector<std::pair<StompBoxParameter*, std::string>> selections;

	for (auto& kv : loadedPlugins)
	{
		for (auto& param : kv.second->Parameters)
		{
			if (param.EnumValues != &fileType.GetFileNames())
				continue;

			int index = (int)param.GetValue();

			selections.emplace_back(&param, ((index >= 0) && ((size_t)index < param.EnumValues->size())) ? (*param.EnumValues)[index] : "");
		}
	}

	fileType.IndexFiles();

	for (auto& [param, fileName] : selections)
	{
		const auto& fileNames = fileType.GetFileNames();

		auto found = std::find(fileNames.begin(), fileNames.end(), fileName);

		param->SetValue(fileName.empty() || (found == fileNames.end()) ? -1 : (float)(found - fileNames.begin()));
	}

	fprintf(stderr, "Rescanned %s: %zu files\n", folderName.c_str(), fileType.GetFileNames().size());

	return true;
}

StompBox* PluginFactory::FindPlugin(std::string id)
{
	auto iter = loadedPlugins.find(id);
	if (iter != loadedPlugins.end())
	{
		return iter->second;
	}

	return nullptr;
}

