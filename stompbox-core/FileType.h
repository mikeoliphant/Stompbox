#pragma once

#include <string>
#include <vector>
#include <algorithm>
#include <filesystem>
#include <sys/stat.h>

#include "StompBox.h"

// The files of one folder under the data path, of the given extensions. One per folder, shared by every plugin using
// it (PluginFactory::GetFileType); PluginFactory::RescanFiles updates it.

class FileType
{
protected:
	std::string folderName;
	std::vector<std::string> fileExtensions;
	std::filesystem::path folderPath;
	std::vector<std::string> fileNames;
	std::vector<std::filesystem::path> filePaths;


public:
	FileType(const std::string folderName, const std::vector<std::string> fileExtensions, const std::filesystem::path& basePath) :
		folderName(folderName),
		fileExtensions(fileExtensions),
		folderPath(basePath / folderName)
	{
		IndexFiles();
	}

	void IndexFiles()
	{
		fileNames.clear();
		filePaths.clear();

		if (!std::filesystem::exists(folderPath))
			std::filesystem::create_directory(folderPath);

		struct stat fstat;

		if (stat(folderPath.string().c_str(), &fstat) == 0)
		{
			for (const auto& entry : std::filesystem::directory_iterator(folderPath))
			{
				auto extension = entry.path().extension().string();

				std::transform(extension.begin(), extension.end(), extension.begin(),
					[](unsigned char c) { return std::tolower(c); });

				for (const auto& fileExtension : fileExtensions)
				{
					if (fileExtension == extension)
					{
						filePaths.push_back(entry.path());

						break;
					}
				}
			}
		}

		std::sort(filePaths.begin(), filePaths.end());

		for (const auto& entry : filePaths)
		{
			auto filename = entry.filename().replace_extension();

			fileNames.push_back(filename.string());
		}
	}

	const std::string& GetFolderName() const
	{
		return folderName;
	}

	const std::filesystem::path& GetFolderPath() const
	{
		return folderPath;
	}

	const std::vector<std::string>& GetFileExtensions() const
	{
		return fileExtensions;
	}

	// Makes a parameter a file parameter of this folder (value -1 for none)
	void BindParameter(StompBoxParameter& param) const
	{
		param.ParameterType = PARAMETER_TYPE_FILE;
		param.FilePath = folderName;
		param.EnumValues = &fileNames;
		param.FileExtensions = &fileExtensions;
		param.DefaultValue = -1;
		param.MinValue = -1;
	}

	const std::vector<std::string>& GetFileNames() const
	{
		return fileNames;
	}

	const std::vector<std::filesystem::path>& GetFilePaths() const
	{
		return filePaths;
	}
};

template<typename T>
class FileLoader
{
private:
	const FileType& fileType;
	std::filesystem::path loadedPath;	// Empty for none: by path, so a rescan that only moves indices reloads nothing
	T* loadedData;
	T* stagedData;
	T* toDeleteData;
	bool haveStagedData;

protected:
	virtual T* LoadFromFile(const std::filesystem::path& loadPath)
	{
		(void)loadPath;

		return nullptr;
	}

public:
	FileLoader(const FileType& fileType) :
		fileType(fileType),
		loadedData(nullptr),
		stagedData(nullptr),
		toDeleteData(nullptr),
		haveStagedData(false)
	{

	}

	~FileLoader()
	{
		if (loadedData != nullptr)
			delete loadedData;

		if (stagedData != nullptr)
			delete stagedData;

		if (toDeleteData != nullptr)
			delete toDeleteData;
	}

	const FileType& GetFileType()
	{
		return fileType;
	}

	void LoadIndex(int index)
	{
		std::filesystem::path path;

		if ((index >= 0) && ((size_t)index < fileType.GetFilePaths().size()))
			path = fileType.GetFilePaths()[index];

		if (path != loadedPath)
			LoadPath(path);
	}

	// Loads the current file again (after a sample rate change)
	void Reload()
	{
		if (!loadedPath.empty())
			LoadPath(loadedPath);
	}

private:
	void LoadPath(const std::filesystem::path& path)
	{
		loadedPath = path;

		if (path.empty())
		{
			stagedData = nullptr;
		}
		else
		{
			if (toDeleteData != nullptr)
			{
				delete toDeleteData;
				toDeleteData = nullptr;
			}

			stagedData = LoadFromFile(path);
		}

		haveStagedData = true;
	}

public:

	T* GetCurrentData()
	{
		if (haveStagedData)
		{
			toDeleteData = loadedData;
			loadedData = stagedData;
			stagedData = nullptr;

			haveStagedData = false;
		}

		return loadedData;
	}
};
