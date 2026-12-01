#pragma once

#include <string>
#include <vector>
#include <algorithm>
#include <atomic>
#include <filesystem>
#include <sys/stat.h>

#include "StompBox.h"
#include "PathUtf8.h"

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

		if (std::filesystem::is_directory(folderPath))
		{
			for (const auto& entry : std::filesystem::directory_iterator(folderPath))
			{
				auto extension = PathToUtf8(entry.path().extension());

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

			fileNames.push_back(PathToUtf8(filename));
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

// Loads a FileType's files on the thread setting the parameter (LoadIndex), for the audio thread to take
// (GetCurrentData). The handoff is two atomic slots: a loaded file waits in "pending" until the audio thread swaps it
// in; the file it replaces goes to "retired". Only the loading thread frees anything (a load the audio thread never
// took, retired files); the audio thread only swaps pointers.
template<typename T>
class FileLoader
{
private:
	// A loaded file (or none) on its way to the audio thread, or on its way back to be freed
	struct Slot
	{
		T* Data;
		Slot* Next;
	};

	const FileType& fileType;
	std::filesystem::path loadedPath;	// Empty for none: by path, so a rescan that only moves indices reloads nothing
	T* currentData = nullptr;	// The audio thread's
	std::atomic<Slot*> pending = nullptr;
	std::atomic<Slot*> retired = nullptr;	// A list: the audio thread can retire more than one before they're freed

protected:
	virtual T* LoadFromFile(const std::filesystem::path& loadPath)
	{
		(void)loadPath;

		return nullptr;
	}

public:
	FileLoader(const FileType& fileType) :
		fileType(fileType)
	{
	}

	virtual ~FileLoader()
	{
		FreeRetired();

		FreeSlot(pending.exchange(nullptr));

		delete currentData;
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

	// The audio thread's: the current file, taking a newly loaded one first
	T* GetCurrentData()
	{
		Slot* slot = pending.exchange(nullptr);

		if (slot != nullptr)
		{
			// The slot goes back holding the file it replaces
			T* replaced = currentData;

			currentData = slot->Data;
			slot->Data = replaced;

			slot->Next = retired.load();

			while (!retired.compare_exchange_weak(slot->Next, slot))
			{
			}
		}

		return currentData;
	}

private:
	void LoadPath(const std::filesystem::path& path)
	{
		FreeRetired();

		loadedPath = path;

		T* data = path.empty() ? nullptr : LoadFromFile(path);

		// A load the audio thread didn't take yet is replaced, and freed
		FreeSlot(pending.exchange(new Slot { data, nullptr }));
	}

	void FreeRetired()
	{
		Slot* slot = retired.exchange(nullptr);

		while (slot != nullptr)
		{
			Slot* next = slot->Next;

			FreeSlot(slot);

			slot = next;
		}
	}

	static void FreeSlot(Slot* slot)
	{
		if (slot == nullptr)
			return;

		delete slot->Data;
		delete slot;
	}
};
